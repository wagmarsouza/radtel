using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace RadtelFirmwareExtractor
{
    internal static class TestRunner
    {
        private static readonly List<string> Results = new List<string>();
        private static int passed;
        private static int failed;

        private static int Main(string[] args)
        {
            Run("valid Intel HEX", TestValidHex);
            Run("bad checksum", TestBadChecksum);
            Run("missing EOF", TestMissingEof);
            Run("non-PE rejected", TestNonPe);
            Run("truncated PE rejected", TestTruncatedPe);
            Run("ASCII candidate in PE overlay", TestAsciiCandidate);
            Run("UTF-16LE candidate", TestUnicodeCandidate);
            Run("concatenated records", TestConcatenatedRecords);
            Run("multiple candidates", TestMultipleCandidates);
            Run("invalid candidate is marked invalid", TestInvalidCandidate);
            Run("logical comparison equal", TestComparisonEqual);
            Run("logical comparison detects byte difference", TestComparisonDifference);
            Run("safe output name", TestSafeName);
            Run("Unicode path", TestUnicodePath);
            Run("package size safety limit", TestSizeLimit);
            Run("cancellation", TestCancellation);
            Run("JSON manifest omits private path", TestManifestPrivacy);
            Run("HEX to BIN", TestHexToBin);
            Run("HEX to BIN gap fill", TestHexToBinGapFill);
            Run("BIN to HEX round trip", TestBinToHexRoundTrip);
            Run("BIN to HEX crosses 64 KiB boundary", TestBinToHexBoundary);

            string report = "Tests executed at " + DateTime.Now.ToString("s") + Environment.NewLine +
                "Passed: " + passed + Environment.NewLine + "Failed: " + failed + Environment.NewLine + Environment.NewLine +
                String.Join(Environment.NewLine, Results.ToArray()) + Environment.NewLine;
            Console.Write(report);
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "test-results.txt"), report);
            return failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try { test(); passed++; Results.Add("PASS  " + name); }
            catch (Exception ex) { failed++; Results.Add("FAIL  " + name + " — " + ex.Message); }
        }

        private static void TestValidHex()
        {
            HexParseResult value = IntelHexParser.ParseBytes(Encoding.ASCII.GetBytes(Hex(1, true, true)), "valid.hex");
            Assert(value.IsValid, "valid file rejected");
            Assert(value.DataByteCount == 4, "wrong byte count");
            Assert(value.StartAddress == 0x08002800, "wrong start address");
        }

        private static void TestBadChecksum()
        {
            string text = Hex(1, true, true).Replace("01020304CA", "01020304CB");
            Assert(!IntelHexParser.ParseBytes(Encoding.ASCII.GetBytes(text), "bad.hex").IsValid, "bad checksum accepted");
        }

        private static void TestMissingEof()
        {
            Assert(!IntelHexParser.ParseBytes(Encoding.ASCII.GetBytes(Hex(1, false, true)), "missing.hex").IsValid, "missing EOF accepted");
        }

        private static void TestNonPe()
        {
            Assert(!PeAnalyzer.Analyze(Encoding.ASCII.GetBytes("not a PE")).IsPortableExecutable, "non-PE accepted");
        }

        private static void TestTruncatedPe()
        {
            byte[] value = new byte[64]; value[0] = (byte)'M'; value[1] = (byte)'Z'; value[0x3C] = 0x7F;
            Assert(!PeAnalyzer.Analyze(value).IsPortableExecutable, "truncated PE accepted");
        }

        private static void TestAsciiCandidate()
        {
            byte[] package = Fixture(Encoding.ASCII.GetBytes(Hex(1, true, true)));
            PeAnalysisResult pe = PeAnalyzer.Analyze(package);
            List<FirmwareCandidate> values = CandidateScanner.Scan(package, pe);
            Assert(pe.IsPortableExecutable, "fixture PE invalid");
            Assert(values.Count >= 1 && values.Any(x => x.Hex.IsValid), "ASCII candidate not found");
            Assert(values.Any(x => x.Region == "PE overlay"), "overlay provenance missing");
        }

        private static void TestUnicodeCandidate()
        {
            byte[] package = Fixture(Encoding.Unicode.GetBytes(Hex(2, true, true)));
            List<FirmwareCandidate> values = CandidateScanner.Scan(package, PeAnalyzer.Analyze(package));
            Assert(values.Any(x => x.EncodingName.StartsWith("UTF-16LE") && x.Hex.IsValid), "Unicode candidate not found");
        }

        private static void TestConcatenatedRecords()
        {
            string joined = Hex(3, true, false);
            List<FirmwareCandidate> values = CandidateScanner.Scan(Fixture(Encoding.ASCII.GetBytes(joined)), PeAnalyzer.Analyze(Fixture(Encoding.ASCII.GetBytes(joined))));
            Assert(values.Any(x => x.Hex.IsValid && x.Transformation.Contains("reconstructed")), "concatenated records not reconstructed");
        }

        private static void TestMultipleCandidates()
        {
            byte[] first = Encoding.ASCII.GetBytes(Hex(4, true, true));
            byte[] second = Encoding.ASCII.GetBytes(Hex(5, true, true));
            byte[] combined = new byte[first.Length + 7 + second.Length];
            Buffer.BlockCopy(first, 0, combined, 0, first.Length);
            Buffer.BlockCopy(second, 0, combined, first.Length + 7, second.Length);
            List<FirmwareCandidate> values = CandidateScanner.Scan(Fixture(combined), PeAnalyzer.Analyze(Fixture(combined)));
            Assert(values.Count >= 2, "multiple candidates collapsed");
        }

        private static void TestInvalidCandidate()
        {
            string text = Hex(6, true, true).Replace("06070809B6", "06070809B7");
            List<FirmwareCandidate> values = CandidateScanner.Scan(Fixture(Encoding.ASCII.GetBytes(text)), PeAnalyzer.Analyze(Fixture(Encoding.ASCII.GetBytes(text))));
            Assert(values.Count >= 1 && !values[0].Hex.IsValid, "invalid candidate not reported");
        }

        private static void TestComparisonEqual()
        {
            HexParseResult a = IntelHexParser.ParseBytes(Encoding.ASCII.GetBytes(Hex(7, true, true)), "a");
            HexParseResult b = IntelHexParser.ParseBytes(Encoding.ASCII.GetBytes(Hex(7, true, true).Replace("\r\n", "\n").ToLowerInvariant()), "b");
            Assert(HexComparer.Compare(a, b, 10).LogicalEqual, "format-only difference reported as data change");
        }

        private static void TestComparisonDifference()
        {
            HexParseResult a = IntelHexParser.ParseBytes(Encoding.ASCII.GetBytes(Hex(8, true, true)), "a");
            HexParseResult b = IntelHexParser.ParseBytes(Encoding.ASCII.GetBytes(Hex(9, true, true)), "b");
            Assert(HexComparer.Compare(a, b, 10).DifferentBytes == 4, "byte differences not counted");
        }

        private static void TestSafeName()
        {
            string value = Reports.SafeOutputBaseName("..\\bad:name.exe");
            Assert(!value.Contains("..") && !value.Contains(":"), "unsafe output name");
        }

        private static void TestUnicodePath()
        {
            string root = Path.Combine(Path.GetTempPath(), "radtel_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            string path = Path.Combine(root, "rádio pacote.exe");
            try
            {
                File.WriteAllBytes(path, Fixture(Encoding.ASCII.GetBytes(Hex(10, true, true))));
                Assert(PackageAnalyzer.Analyze(path, null).Candidates.Count >= 1, "Unicode path failed");
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }

        private static void TestSizeLimit()
        {
            string path = Path.Combine(Path.GetTempPath(), "radtel_large_" + Guid.NewGuid().ToString("N") + ".exe");
            try
            {
                using (FileStream stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write)) stream.SetLength(PackageAnalyzer.MaximumPackageSize + 1);
                bool rejected = false;
                try { PackageAnalyzer.Analyze(path, null); } catch (InvalidDataException) { rejected = true; }
                Assert(rejected, "oversized package accepted");
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        private static void TestCancellation()
        {
            bool cancelled = false;
            try { CandidateScanner.Scan(Fixture(new byte[0]), PeAnalyzer.Analyze(Fixture(new byte[0])), delegate { return true; }); }
            catch (OperationCanceledException) { cancelled = true; }
            Assert(cancelled, "cancellation ignored");
        }

        private static void TestManifestPrivacy()
        {
            byte[] package = Fixture(Encoding.ASCII.GetBytes(Hex(11, true, true)));
            PackageAnalysisResult analysis = new PackageAnalysisResult { PackageName = "package.exe", PackagePath = "C:\\private\\package.exe", Pe = PeAnalyzer.Analyze(package) };
            FirmwareCandidate value = CandidateScanner.Scan(package, analysis.Pe)[0];
            string json = Reports.PackageManifestJson(analysis, value);
            Assert(!json.Contains("C:\\private"), "private path leaked");
        }

        private static void TestHexToBin()
        {
            HexParseResult value = IntelHexParser.ParseBytes(Encoding.ASCII.GetBytes(Hex(12, true, true)), "input.hex");
            BinaryConversionResult converted = HexBinConverter.HexToBinary(value, 0xFF);
            Assert(converted.BaseAddress == 0x08002800 && converted.Bytes.SequenceEqual(new byte[] { 12, 13, 14, 15 }), "HEX to BIN data mismatch");
        }

        private static void TestHexToBinGapFill()
        {
            string text = Record(0, 4, new byte[] { 0x08, 0x00 }) + "\r\n" + Record(0x2800, 0, new byte[] { 1 }) + "\r\n" + Record(0x2802, 0, new byte[] { 3 }) + "\r\n" + Record(0, 1, new byte[0]);
            BinaryConversionResult converted = HexBinConverter.HexToBinary(IntelHexParser.ParseBytes(Encoding.ASCII.GetBytes(text), "gap.hex"), 0xFF);
            Assert(converted.Bytes.SequenceEqual(new byte[] { 1, 0xFF, 3 }) && converted.FilledGapBytes == 1, "gap fill mismatch");
        }

        private static void TestBinToHexRoundTrip()
        {
            byte[] binary = Enumerable.Range(0, 100).Select(x => (byte)x).ToArray();
            byte[] hex = Encoding.ASCII.GetBytes(HexBinConverter.BinaryToHex(binary, 0x08002800, 16));
            HexParseResult parsed = IntelHexParser.ParseBytes(hex, "roundtrip.hex");
            Assert(parsed.IsValid && parsed.Memory.Values.SequenceEqual(binary), "BIN to HEX round trip failed");
        }

        private static void TestBinToHexBoundary()
        {
            byte[] binary = Enumerable.Range(0, 64).Select(x => (byte)x).ToArray();
            HexParseResult parsed = IntelHexParser.ParseBytes(Encoding.ASCII.GetBytes(HexBinConverter.BinaryToHex(binary, 0x0800FFF0, 32)), "boundary.hex");
            Assert(parsed.IsValid && parsed.StartAddress == 0x0800FFF0 && parsed.EndAddress == 0x0801002F, "64 KiB boundary failed");
        }

        private static byte[] Fixture(byte[] overlay)
        {
            byte[] executable = File.ReadAllBytes(Assembly.GetExecutingAssembly().Location);
            byte[] value = new byte[executable.Length + overlay.Length];
            Buffer.BlockCopy(executable, 0, value, 0, executable.Length);
            Buffer.BlockCopy(overlay, 0, value, executable.Length, overlay.Length);
            return value;
        }

        private static string Hex(int seed, bool eof, bool newLines)
        {
            byte[] data = { (byte)seed, (byte)(seed + 1), (byte)(seed + 2), (byte)(seed + 3) };
            string separator = newLines ? "\r\n" : "";
            string value = Record(0, 4, new byte[] { 0x08, 0x00 }) + separator + Record(0x2800, 0, data);
            if (eof) value += separator + Record(0, 1, new byte[0]);
            return value;
        }

        private static string Record(int address, int type, byte[] data)
        {
            List<byte> bytes = new List<byte>();
            bytes.Add((byte)data.Length); bytes.Add((byte)(address >> 8)); bytes.Add((byte)address); bytes.Add((byte)type); bytes.AddRange(data);
            int sum = bytes.Sum(x => (int)x) & 0xFF;
            bytes.Add((byte)((256 - sum) & 0xFF));
            return ":" + String.Concat(bytes.Select(x => x.ToString("X2")).ToArray());
        }

        private static void Assert(bool value, string message)
        {
            if (!value) throw new InvalidOperationException(message);
        }
    }
}
