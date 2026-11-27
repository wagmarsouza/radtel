using System;
using System.Collections.Generic;

namespace RadtelUniversalUploader
{
    internal enum RadioModel
    {
        Rt1000Pro,
        Rt1000
    }

    internal sealed class CompatibilityResult
    {
        public bool CanSimulate;
        public bool CanRealUpdate;
        public string Summary;
        public readonly List<string> Checks = new List<string>();
    }

    internal static class FirmwarePolicy
    {
        public const uint KnownDataEnd = 0x0803E3DB;
        public const int KnownDataLength = 244700;
        public const string OriginalProtocolImageSha256 = "3CFBA57AFF3708ED1B2E4163A3D2590D6C3A17E9832F41882CCA7780405042CD";

        public static CompatibilityResult Evaluate(HexParseResult hex, RadioModel model)
        {
            CompatibilityResult result = new CompatibilityResult();
            if (hex == null)
            {
                result.Summary = "No firmware loaded.";
                return result;
            }
            if (!hex.IsValid)
            {
                result.Summary = "Invalid firmware; update blocked.";
                result.Checks.Add("FAIL — Intel HEX integrity.");
                return result;
            }
            result.Checks.Add("OK — syntax, record lengths, checksums, and EOF.");

            bool inRange = true;
            foreach (uint address in hex.Memory.Keys)
            {
                if (address < IntelHexParser.ProtocolStart || address > IntelHexParser.ProtocolEnd)
                {
                    inRange = false;
                    break;
                }
            }
            if (!inRange)
            {
                result.Summary = "Data exists outside the verified application region; update blocked.";
                result.Checks.Add("FAIL — allowed region: 0x08002800–0x0803FFFF.");
                return result;
            }
            result.Checks.Add("OK — no byte overlaps the protected 0x08000000–0x080027FF region.");

            bool exactFootprint = hex.StartAddress == IntelHexParser.ProtocolStart &&
                                  hex.EndAddress == KnownDataEnd &&
                                  hex.DataByteCount == KnownDataLength &&
                                  hex.Segments.Count == 1;
            if (!exactFootprint)
            {
                result.CanSimulate = true;
                result.Summary = "The region is allowed, but the layout differs from the reference firmware; real update blocked.";
                result.Checks.Add("FAIL — expected layout: 244,700 contiguous bytes, 0x08002800–0x0803E3DB.");
                return result;
            }
            result.Checks.Add("OK — data layout matches the verified original pattern.");

            uint stackPointer = ReadUInt32(hex, IntelHexParser.ProtocolStart);
            uint resetVector = ReadUInt32(hex, IntelHexParser.ProtocolStart + 4);
            bool vectorPlausible = stackPointer >= 0x20000000 && stackPointer < 0x20100000 &&
                                   (resetVector & 1) == 1 &&
                                   (resetVector & 0xFFFFFFFE) >= IntelHexParser.ProtocolStart &&
                                   (resetVector & 0xFFFFFFFE) <= IntelHexParser.ProtocolEnd;
            if (!vectorPlausible)
            {
                result.CanSimulate = true;
                result.Summary = "Cortex-M vectors are incompatible with the reference image; real update blocked.";
                result.Checks.Add("FAIL — stack pointer or reset vector is outside the verified ranges.");
                return result;
            }
            result.Checks.Add("OK — plausible Cortex-M initial vector (SP 0x" + stackPointer.ToString("X8") + ", reset 0x" + resetVector.ToString("X8") + ").");

            result.CanSimulate = true;
            result.CanRealUpdate = true;
            if (model == RadioModel.Rt1000)
                result.Checks.Add("OK — on 2026-11-24, Radtel's official page distributed V1.23 jointly for RT-1000/RT-1000PRO.");
            if (String.Equals(hex.ProtocolImageSha256, OriginalProtocolImageSha256, StringComparison.OrdinalIgnoreCase))
            {
                result.Summary = "Compatible with the selected model; binary image is identical to the original.";
                result.Checks.Add("OK — writer image SHA-256 matches the original reference.");
            }
            else
            {
                result.Summary = "Structurally and memory-map compatible with the selected model; content is an external variant.";
                result.Checks.Add("WARNING — content differs from the reference; the original uploader has no digital signature.");
            }
            return result;
        }

        private static uint ReadUInt32(HexParseResult hex, uint address)
        {
            byte b0, b1, b2, b3;
            if (!hex.Memory.TryGetValue(address, out b0) ||
                !hex.Memory.TryGetValue(address + 1, out b1) ||
                !hex.Memory.TryGetValue(address + 2, out b2) ||
                !hex.Memory.TryGetValue(address + 3, out b3)) return 0;
            return (uint)(b0 | (b1 << 8) | (b2 << 16) | (b3 << 24));
        }
    }
}
