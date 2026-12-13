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
        public const string OriginalProtocolImageSha256 = "3CFBA57AFF3708ED1B2E4163A3D2590D6C3A17E9832F41882CCA7780405042CD";

        public static CompatibilityResult Evaluate(HexParseResult hex, RadioModel model)
        {
            CompatibilityResult result = new CompatibilityResult();
            if (hex == null)
            {
                result.Summary = "Nenhum firmware carregado.";
                return result;
            }
            if (!hex.IsValid)
            {
                result.Summary = "Firmware inválido; atualização bloqueada.";
                result.Checks.Add("FALHA — integridade Intel HEX.");
                return result;
            }
            result.Checks.Add("OK — sintaxe, comprimentos, checksums e EOF.");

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
                result.Summary = "Há dados fora da região de aplicação comprovada; atualização bloqueada.";
                result.Checks.Add("FALHA — região permitida: 0x08002800–0x0803FFFF.");
                return result;
            }
            result.Checks.Add("OK — nenhum byte invade a região protegida 0x08000000–0x080027FF.");

            bool contiguousLayout = hex.StartAddress == IntelHexParser.ProtocolStart &&
                                    hex.EndAddress.HasValue &&
                                    hex.DataByteCount == (int)(hex.EndAddress.Value - IntelHexParser.ProtocolStart + 1) &&
                                    hex.Segments.Count == 1;
            if (!contiguousLayout)
            {
                result.CanSimulate = true;
                result.Summary = "A imagem deve ser contínua desde o início da aplicação; atualização real bloqueada.";
                result.Checks.Add("FALHA — dados contínuos desde 0x08002800, terminando até 0x0803FFFF (máximo de 251.904 bytes).");
                return result;
            }
            result.Checks.Add("OK — dados contínuos cabem na imagem de 251.904 bytes enviada pelo gravador original.");

            uint stackPointer = ReadUInt32(hex, IntelHexParser.ProtocolStart);
            uint resetVector = ReadUInt32(hex, IntelHexParser.ProtocolStart + 4);
            bool vectorPlausible = stackPointer >= 0x20000000 && stackPointer < 0x20100000 &&
                                   (resetVector & 1) == 1 &&
                                   (resetVector & 0xFFFFFFFE) >= IntelHexParser.ProtocolStart &&
                                   (resetVector & 0xFFFFFFFE) <= IntelHexParser.ProtocolEnd;
            if (!vectorPlausible)
            {
                result.CanSimulate = true;
                result.Summary = "Vetores Cortex-M incompatíveis com a imagem de referência; atualização real bloqueada.";
                result.Checks.Add("FALHA — stack pointer ou reset vector fora das faixas comprovadas.");
                return result;
            }
            result.Checks.Add("OK — vetor inicial Cortex-M plausível (SP 0x" + stackPointer.ToString("X8") + ", reset 0x" + resetVector.ToString("X8") + ").");

            result.CanSimulate = true;
            result.CanRealUpdate = true;
            if (model == RadioModel.Rt1000)
                result.Checks.Add("OK — a página oficial Radtel de 24/11/2026 distribui o firmware V1.23 conjuntamente para RT-1000/RT-1000PRO.");
            if (String.Equals(hex.ProtocolImageSha256, OriginalProtocolImageSha256, StringComparison.OrdinalIgnoreCase))
            {
                result.Summary = "Compatível com o modelo selecionado; imagem binária idêntica à original.";
                result.Checks.Add("OK — SHA-256 da imagem entregue ao gravador coincide com a referência original.");
            }
            else
            {
                result.Summary = "Compatível por estrutura e mapa com o modelo selecionado; conteúdo é uma variante externa.";
                result.Checks.Add("AVISO — conteúdo difere da referência; não há assinatura digital no uploader original.");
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
