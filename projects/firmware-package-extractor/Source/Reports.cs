using System;
using System.IO;
using System.Text;

namespace RadtelFirmwareExtractor
{
    internal static class Reports
    {
        public static string PackageReport(PackageAnalysisResult analysis, FirmwareCandidate candidate)
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine(B("Radtel Firmware Package Extractor — relatório de procedência", "Radtel Firmware Package Extractor — provenance report"));
            text.AppendLine(B("Gerado em UTC: ", "Generated UTC: ") + DateTime.UtcNow.ToString("u"));
            text.AppendLine(B("Nome do pacote: ", "Package name: ") + analysis.PackageName);
            text.AppendLine(B("SHA-256 do pacote: ", "Package SHA-256: ") + analysis.Pe.FileSha256);
            text.AppendLine(B("Tamanho do pacote: ", "Package size: ") + analysis.Pe.FileSize);
            text.AppendLine("PE: " + analysis.Pe.IsPortableExecutable);
            text.AppendLine(B("Arquitetura: ", "Architecture: ") + analysis.Pe.Architecture);
            text.AppendLine(B("Cabeçalho CLR: ", "CLR header: ") + analysis.Pe.HasClrHeader);
            text.AppendLine(B("Tabela de certificados presente: ", "Certificate table present: ") + analysis.Pe.HasCertificateTable);
            text.AppendLine(B("Tamanho do overlay: ", "Overlay size: ") + analysis.Pe.OverlaySize);
            text.AppendLine(B("Candidato: ", "Candidate: ") + candidate.Id);
            text.AppendLine(B("Offset no arquivo: 0x", "File offset: 0x") + candidate.FileOffset.ToString("X"));
            text.AppendLine(B("Região: ", "Region: ") + LocalRegion(candidate.Region));
            text.AppendLine(B("Codificação: ", "Encoding: ") + candidate.EncodingName);
            text.AppendLine(B("Método: busca estática por registros Intel HEX coerentes", "Method: Static raw-byte scan for coherent Intel HEX records"));
            text.AppendLine(B("Transformação: ", "Transformation: ") + LocalTransformation(candidate));
            text.AppendLine(B("SHA-256 extraído: ", "Extracted SHA-256: ") + candidate.Hex.ContentSha256);
            text.AppendLine(B("Intel HEX válido: ", "Valid Intel HEX: ") + candidate.Hex.IsValid);
            text.AppendLine(B("Registros: ", "Records: ") + candidate.Hex.RecordCount);
            text.AppendLine(B("Bytes de dados: ", "Data bytes: ") + candidate.Hex.DataByteCount);
            text.AppendLine(B("Segmentos: ", "Segments: ") + candidate.Hex.Segments.Count);
            text.AppendLine(B("Intervalo de endereços: ", "Address range: ") + AddressRange(candidate.Hex));
            text.AppendLine(B("Erros: ", "Errors: ") + candidate.Hex.Errors.Count);
            foreach (HexIssue issue in candidate.Hex.Errors) text.AppendLine("ERROR " + issue);
            text.AppendLine(B("Avisos: ", "Warnings: ") + candidate.Hex.Warnings.Count);
            foreach (HexIssue issue in candidate.Hex.Warnings) text.AppendLine("WARNING " + issue);
            text.AppendLine(B("Aviso: a extração não comprova compatibilidade ou segurança no hardware.", "Notice: extraction does not prove hardware compatibility or safety."));
            return text.ToString();
        }

        public static string PackageManifestJson(PackageAnalysisResult analysis, FirmwareCandidate candidate)
        {
            StringBuilder json = new StringBuilder();
            json.AppendLine("{");
            Property(json, "schema", "radtel-firmware-extractor-manifest-v1", true);
            Property(json, "generatedUtc", DateTime.UtcNow.ToString("o"), true);
            Property(json, "packageName", analysis.PackageName, true);
            Property(json, "packageSha256", analysis.Pe.FileSha256, true);
            Number(json, "packageSize", analysis.Pe.FileSize, true);
            Property(json, "architecture", analysis.Pe.Architecture, true);
            Boolean(json, "hasClrHeader", analysis.Pe.HasClrHeader, true);
            Boolean(json, "hasCertificateTable", analysis.Pe.HasCertificateTable, true);
            Number(json, "candidate", candidate.Id, true);
            Number(json, "fileOffset", candidate.FileOffset, true);
            Property(json, "region", candidate.Region, true);
            Property(json, "encoding", candidate.EncodingName, true);
            Property(json, "method", candidate.ExtractionMethod, true);
            Property(json, "transformation", candidate.Transformation, true);
            Property(json, "extractedSha256", candidate.Hex.ContentSha256, true);
            Boolean(json, "validIntelHex", candidate.Hex.IsValid, true);
            Number(json, "recordCount", candidate.Hex.RecordCount, true);
            Number(json, "dataByteCount", candidate.Hex.DataByteCount, true);
            Property(json, "addressRange", AddressRange(candidate.Hex), false);
            json.AppendLine("}");
            return json.ToString();
        }

        public static string ComparisonReport(HexParseResult candidate, HexParseResult reference, ComparisonResult comparison)
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine(B("Comparação lógica de memória Intel HEX", "Intel HEX logical memory comparison"));
            text.AppendLine(B("SHA-256 do candidato: ", "Candidate SHA-256: ") + candidate.ContentSha256);
            text.AppendLine(B("SHA-256 da referência: ", "Reference SHA-256: ") + reference.ContentSha256);
            text.AppendLine(B("Intervalo do candidato: ", "Candidate range: ") + AddressRange(candidate));
            text.AppendLine(B("Intervalo da referência: ", "Reference range: ") + AddressRange(reference));
            text.AppendLine(B("Bytes iguais: ", "Equal bytes: ") + comparison.EqualBytes);
            text.AppendLine(B("Bytes diferentes: ", "Different bytes: ") + comparison.DifferentBytes);
            text.AppendLine(B("Somente no candidato: ", "Only candidate: ") + comparison.OnlyLeftBytes);
            text.AppendLine(B("Somente na referência: ", "Only reference: ") + comparison.OnlyRightBytes);
            text.AppendLine(B("Igualdade lógica: ", "Logical equality: ") + comparison.LogicalEqual);
            text.AppendLine();
            text.AppendLine(B("Primeiras diferenças:", "First differences:"));
            foreach (string difference in comparison.FirstDifferences) text.AppendLine(difference);
            return text.ToString();
        }

        private static string B(string portuguese, string english)
        {
            return L.Portuguese ? portuguese : english;
        }

        private static string LocalRegion(string region)
        {
            if (!L.Portuguese) return region;
            if (region.StartsWith("PE section ")) return "seção PE " + region.Substring(11);
            if (region == "PE overlay") return "overlay PE";
            if (region == "PE headers or metadata") return "cabeçalhos ou metadados PE";
            return region;
        }

        private static string LocalTransformation(FirmwareCandidate candidate)
        {
            if (!L.Portuguese) return candidate.Transformation;
            if (candidate.Transformation.IndexOf("reconstructed", StringComparison.OrdinalIgnoreCase) >= 0)
                return "decodificação " + candidate.EncodingName + "; separadores CRLF reconstruídos entre registros concatenados.";
            return "decodificação " + candidate.EncodingName + "; separadores lógicos preservados.";
        }

        public static string SafeOutputBaseName(string packageName)
        {
            string name = Path.GetFileNameWithoutExtension(packageName) ?? "package";
            foreach (char invalid in Path.GetInvalidFileNameChars()) name = name.Replace(invalid, '_');
            name = name.Replace("..", "_").Trim('.', ' ');
            return String.IsNullOrEmpty(name) ? "package" : name;
        }

        private static string AddressRange(HexParseResult value)
        {
            if (!value.StartAddress.HasValue || !value.EndAddress.HasValue) return "n/a";
            return "0x" + value.StartAddress.Value.ToString("X8") + "–0x" + value.EndAddress.Value.ToString("X8");
        }

        private static void Property(StringBuilder json, string name, string value, bool comma)
        {
            json.Append("  \"").Append(Escape(name)).Append("\": \"").Append(Escape(value ?? "")).Append("\"");
            json.AppendLine(comma ? "," : "");
        }

        private static void Number(StringBuilder json, string name, long value, bool comma)
        {
            json.Append("  \"").Append(Escape(name)).Append("\": ").Append(value);
            json.AppendLine(comma ? "," : "");
        }

        private static void Boolean(StringBuilder json, string name, bool value, bool comma)
        {
            json.Append("  \"").Append(Escape(name)).Append("\": ").Append(value ? "true" : "false");
            json.AppendLine(comma ? "," : "");
        }

        private static string Escape(string value)
        {
            StringBuilder escaped = new StringBuilder();
            foreach (char c in value)
            {
                if (c == '\\') escaped.Append("\\\\");
                else if (c == '"') escaped.Append("\\\"");
                else if (c == '\r') escaped.Append("\\r");
                else if (c == '\n') escaped.Append("\\n");
                else if (c < 32) escaped.Append("\\u").Append(((int)c).ToString("X4"));
                else escaped.Append(c);
            }
            return escaped.ToString();
        }
    }
}
