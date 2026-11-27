using System;
using System.IO;
using System.Text;

namespace RadtelFirmwareExtractor
{
    internal static class PrivateValidator
    {
        private static int Main(string[] args)
        {
            if (args.Length != 3)
            {
                Console.Error.WriteLine("Usage: PrivateValidator <package.exe> <reference.hex> <output-directory>");
                return 2;
            }
            string packagePath = Path.GetFullPath(args[0]);
            string referencePath = Path.GetFullPath(args[1]);
            string output = Path.GetFullPath(args[2]);
            Directory.CreateDirectory(output);

            PackageAnalysisResult analysis = PackageAnalyzer.Analyze(packagePath, null);
            HexParseResult reference = IntelHexParser.ParseBytes(File.ReadAllBytes(referencePath), Path.GetFileName(referencePath));
            StringBuilder summary = new StringBuilder();
            summary.AppendLine("PRIVATE STATIC VALIDATION — DO NOT PUBLISH INPUTS OR OUTPUTS");
            summary.AppendLine("Package: " + analysis.PackageName);
            summary.AppendLine("Package SHA-256: " + analysis.Pe.FileSha256);
            summary.AppendLine("PE valid: " + analysis.Pe.IsPortableExecutable);
            summary.AppendLine("Architecture: " + analysis.Pe.Architecture);
            summary.AppendLine("CLR header: " + analysis.Pe.HasClrHeader);
            summary.AppendLine("Certificate table present: " + analysis.Pe.HasCertificateTable);
            summary.AppendLine("Candidates: " + analysis.Candidates.Count);
            summary.AppendLine("Reference SHA-256: " + reference.ContentSha256);
            summary.AppendLine("Reference valid: " + reference.IsValid);

            foreach (FirmwareCandidate candidate in analysis.Candidates)
            {
                string prefix = "candidate_" + candidate.Id.ToString("00");
                File.WriteAllBytes(Path.Combine(output, prefix + ".hex"), candidate.ExportBytes);
                File.WriteAllText(Path.Combine(output, prefix + ".report.txt"), Reports.PackageReport(analysis, candidate), new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(output, prefix + ".manifest.json"), Reports.PackageManifestJson(analysis, candidate), new UTF8Encoding(false));
                ComparisonResult comparison = HexComparer.Compare(candidate.Hex, reference, 200);
                File.WriteAllText(Path.Combine(output, prefix + ".comparison.txt"), Reports.ComparisonReport(candidate.Hex, reference, comparison), new UTF8Encoding(false));
                summary.AppendLine();
                summary.AppendLine("Candidate " + candidate.Id + ": offset=0x" + candidate.FileOffset.ToString("X") + ", region=" + candidate.Region + ", encoding=" + candidate.EncodingName);
                summary.AppendLine("  valid=" + candidate.Hex.IsValid + ", SHA-256=" + candidate.Hex.ContentSha256 + ", records=" + candidate.Hex.RecordCount + ", bytes=" + candidate.Hex.DataByteCount);
                summary.AppendLine("  logicalEqualReference=" + comparison.LogicalEqual + ", different=" + comparison.DifferentBytes + ", onlyCandidate=" + comparison.OnlyLeftBytes + ", onlyReference=" + comparison.OnlyRightBytes);
            }
            string summaryPath = Path.Combine(output, "private-validation-summary.txt");
            File.WriteAllText(summaryPath, summary.ToString(), new UTF8Encoding(false));
            Console.Write(summary.ToString());
            return analysis.Pe.IsPortableExecutable && analysis.Candidates.Count > 0 ? 0 : 1;
        }
    }
}
