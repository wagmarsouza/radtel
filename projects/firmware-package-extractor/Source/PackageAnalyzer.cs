using System;
using System.IO;

namespace RadtelFirmwareExtractor
{
    internal static class PackageAnalyzer
    {
        public const long MaximumPackageSize = 256L * 1024L * 1024L;

        public static PackageAnalysisResult Analyze(string path, Func<bool> isCancellationRequested)
        {
            if (String.IsNullOrWhiteSpace(path)) throw new ArgumentException("Package path is empty.");
            string fullPath = Path.GetFullPath(path);
            FileInfo info = new FileInfo(fullPath);
            if (!info.Exists) throw new FileNotFoundException("Package was not found.", fullPath);
            if (info.Length <= 0) throw new InvalidDataException("Package is empty.");
            if (info.Length > MaximumPackageSize) throw new InvalidDataException("Package exceeds the 256 MiB safety limit.");
            if (isCancellationRequested != null && isCancellationRequested()) throw new OperationCanceledException();

            byte[] bytes;
            using (FileStream input = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                bytes = new byte[checked((int)input.Length)];
                int read = 0;
                while (read < bytes.Length)
                {
                    int count = input.Read(bytes, read, bytes.Length - read);
                    if (count == 0) throw new EndOfStreamException("Package changed or ended during read.");
                    read += count;
                    if (isCancellationRequested != null && isCancellationRequested()) throw new OperationCanceledException();
                }
            }

            PeAnalysisResult pe = PeAnalyzer.Analyze(bytes);
            PackageAnalysisResult result = new PackageAnalysisResult
            {
                PackagePath = fullPath,
                PackageName = Path.GetFileName(fullPath),
                Pe = pe,
                AnalyzedAtUtc = DateTime.UtcNow
            };
            if (!pe.IsPortableExecutable) return result;
            result.Candidates.AddRange(CandidateScanner.Scan(bytes, pe, isCancellationRequested));
            return result;
        }
    }
}
