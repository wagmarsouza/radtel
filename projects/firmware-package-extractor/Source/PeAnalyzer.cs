using System;
using System.Text;

namespace RadtelFirmwareExtractor
{
    internal static class PeAnalyzer
    {
        public static PeAnalysisResult Analyze(byte[] bytes)
        {
            PeAnalysisResult result = new PeAnalysisResult();
            result.FileSize = bytes == null ? 0 : bytes.LongLength;
            result.FileSha256 = IntelHexParser.Sha256(bytes ?? new byte[0]);
            try
            {
                if (bytes == null || bytes.Length < 0x40) return Fail(result, "File is too small for a DOS header.");
                if (bytes[0] != (byte)'M' || bytes[1] != (byte)'Z') return Fail(result, "DOS MZ signature is missing.");
                uint peOffset = U32(bytes, 0x3C);
                if (peOffset > bytes.Length - 24) return Fail(result, "PE header offset is outside the file.");
                int pe = checked((int)peOffset);
                if (bytes[pe] != (byte)'P' || bytes[pe + 1] != (byte)'E' || bytes[pe + 2] != 0 || bytes[pe + 3] != 0)
                    return Fail(result, "PE signature is missing.");

                ushort machine = U16(bytes, pe + 4);
                ushort sectionCount = U16(bytes, pe + 6);
                result.PeTimestamp = U32(bytes, pe + 8);
                ushort optionalSize = U16(bytes, pe + 20);
                int optional = pe + 24;
                if (optionalSize < 96 || optional > bytes.Length - optionalSize) return Fail(result, "Optional header is truncated.");
                ushort magic = U16(bytes, optional);
                result.Architecture = Architecture(machine, magic);

                int directoryBase;
                int directoryCountOffset;
                if (magic == 0x10B) { directoryBase = optional + 96; directoryCountOffset = optional + 92; }
                else if (magic == 0x20B) { directoryBase = optional + 112; directoryCountOffset = optional + 108; }
                else return Fail(result, "Unsupported optional-header format 0x" + magic.ToString("X4") + ".");

                uint directoryCount = U32(bytes, directoryCountOffset);
                ReadDirectory(bytes, optional, optionalSize, directoryBase, directoryCount, 4, out result.CertificateOffset, out result.CertificateSize);
                result.HasCertificateTable = result.CertificateOffset != 0 && result.CertificateSize != 0 && result.CertificateOffset < bytes.Length;
                ReadDirectory(bytes, optional, optionalSize, directoryBase, directoryCount, 14, out result.ClrRva, out result.ClrSize);
                result.HasClrHeader = result.ClrRva != 0 && result.ClrSize != 0;

                int sectionTable = optional + optionalSize;
                long maximumRawEnd = sectionTable;
                if (sectionCount > 96) return Fail(result, "Unreasonable PE section count.");
                if (sectionTable > bytes.Length - sectionCount * 40) return Fail(result, "PE section table is truncated.");
                for (int i = 0; i < sectionCount; i++)
                {
                    int entry = sectionTable + i * 40;
                    string name = ReadSectionName(bytes, entry);
                    uint virtualSize = U32(bytes, entry + 8);
                    uint virtualAddress = U32(bytes, entry + 12);
                    uint rawSize = U32(bytes, entry + 16);
                    uint rawOffset = U32(bytes, entry + 20);
                    if (rawSize > 0 && ((ulong)rawOffset + rawSize > (ulong)bytes.Length))
                        return Fail(result, "Section " + name + " extends beyond the file.");
                    byte[] sectionBytes = new byte[rawSize];
                    if (rawSize > 0) Buffer.BlockCopy(bytes, checked((int)rawOffset), sectionBytes, 0, checked((int)rawSize));
                    result.Sections.Add(new PeSectionInfo
                    {
                        Name = name,
                        VirtualAddress = virtualAddress,
                        VirtualSize = virtualSize,
                        RawOffset = rawOffset,
                        RawSize = rawSize,
                        Sha256 = IntelHexParser.Sha256(sectionBytes)
                    });
                    long end = (long)rawOffset + rawSize;
                    if (end > maximumRawEnd) maximumRawEnd = end;
                }

                result.OverlayOffset = Math.Min(maximumRawEnd, bytes.LongLength);
                result.OverlaySize = Math.Max(0, bytes.LongLength - result.OverlayOffset);
                result.IsPortableExecutable = true;
                return result;
            }
            catch (Exception ex)
            {
                return Fail(result, "Malformed PE structure: " + ex.Message);
            }
        }

        private static void ReadDirectory(byte[] bytes, int optional, int optionalSize, int baseOffset, uint count, int index, out uint address, out uint size)
        {
            address = size = 0;
            if (count <= index) return;
            int entry = baseOffset + index * 8;
            if (entry < optional || entry > optional + optionalSize - 8 || entry > bytes.Length - 8) return;
            address = U32(bytes, entry);
            size = U32(bytes, entry + 4);
        }

        private static PeAnalysisResult Fail(PeAnalysisResult result, string error)
        {
            result.Error = error;
            result.IsPortableExecutable = false;
            return result;
        }

        private static string Architecture(ushort machine, ushort magic)
        {
            if (machine == 0x014C) return magic == 0x10B ? "x86 / PE32" : "x86";
            if (machine == 0x8664) return "x64 / PE32+";
            if (machine == 0x01C4) return "ARM Thumb-2";
            if (machine == 0xAA64) return "ARM64";
            return "Machine 0x" + machine.ToString("X4");
        }

        private static string ReadSectionName(byte[] bytes, int offset)
        {
            int length = 0;
            while (length < 8 && bytes[offset + length] != 0) length++;
            return Encoding.ASCII.GetString(bytes, offset, length);
        }

        private static ushort U16(byte[] bytes, int offset)
        {
            if (offset < 0 || offset > bytes.Length - 2) throw new ArgumentOutOfRangeException("offset");
            return (ushort)(bytes[offset] | (bytes[offset + 1] << 8));
        }

        private static uint U32(byte[] bytes, int offset)
        {
            if (offset < 0 || offset > bytes.Length - 4) throw new ArgumentOutOfRangeException("offset");
            return (uint)(bytes[offset] | (bytes[offset + 1] << 8) | (bytes[offset + 2] << 16) | (bytes[offset + 3] << 24));
        }
    }
}
