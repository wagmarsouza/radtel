using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RadtelFirmwareExtractor
{
    internal static class CandidateScanner
    {
        private const int MinimumRecords = 2;

        public static List<FirmwareCandidate> Scan(byte[] packageBytes, PeAnalysisResult pe)
        {
            return Scan(packageBytes, pe, null);
        }

        public static List<FirmwareCandidate> Scan(byte[] packageBytes, PeAnalysisResult pe, Func<bool> isCancellationRequested)
        {
            List<FirmwareCandidate> candidates = new List<FirmwareCandidate>();
            HashSet<string> hashes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ThrowIfCancelled(isCancellationRequested);
            ScanText(Encoding.ASCII.GetString(packageBytes), "ASCII", 0, 1, pe, candidates, hashes, isCancellationRequested);
            if (packageBytes.Length >= 2)
            {
                ThrowIfCancelled(isCancellationRequested);
                ScanText(Encoding.Unicode.GetString(packageBytes, 0, packageBytes.Length - (packageBytes.Length & 1)), "UTF-16LE", 0, 2, pe, candidates, hashes, isCancellationRequested);
                if (packageBytes.Length >= 3)
                {
                    ThrowIfCancelled(isCancellationRequested);
                    ScanText(Encoding.Unicode.GetString(packageBytes, 1, (packageBytes.Length - 1) - ((packageBytes.Length - 1) & 1)), "UTF-16LE (odd alignment)", 1, 2, pe, candidates, hashes, isCancellationRequested);
                }
            }
            candidates.Sort(delegate(FirmwareCandidate a, FirmwareCandidate b) { return a.FileOffset.CompareTo(b.FileOffset); });
            for (int i = 0; i < candidates.Count; i++) candidates[i].Id = i + 1;
            return candidates;
        }

        private static void ScanText(string text, string encodingName, int byteBase, int byteMultiplier, PeAnalysisResult pe, List<FirmwareCandidate> output, HashSet<string> hashes, Func<bool> isCancellationRequested)
        {
            int index = 0;
            while (index < text.Length)
            {
                if ((index & 0x3FFF) == 0) ThrowIfCancelled(isCancellationRequested);
                int colon = text.IndexOf(':', index);
                if (colon < 0) break;
                CandidateText candidate;
                if (TryExtract(text, colon, out candidate))
                {
                    byte[] exportBytes = Encoding.ASCII.GetBytes(candidate.ExportText);
                    string hash = IntelHexParser.Sha256(exportBytes);
                    if (!hashes.Contains(hash))
                    {
                        long fileOffset = byteBase + (long)colon * byteMultiplier;
                        HexParseResult parsed = IntelHexParser.ParseBytes(exportBytes, "embedded candidate");
                        output.Add(new FirmwareCandidate
                        {
                            FileOffset = fileOffset,
                            EncodingName = encodingName,
                            Region = pe.RegionForOffset(fileOffset),
                            ExtractionMethod = "Static raw-byte scan for coherent Intel HEX records",
                            Transformation = candidate.ReconstructedDelimiters ? "Decoded " + encodingName + "; reconstructed CRLF delimiters between concatenated records." : "Decoded " + encodingName + "; original record delimiters preserved logically.",
                            ExportText = candidate.ExportText,
                            ExportBytes = exportBytes,
                            Hex = parsed
                        });
                        hashes.Add(hash);
                    }
                    index = Math.Max(colon + 1, candidate.EndIndex);
                }
                else index = colon + 1;
            }
        }

        private static void ThrowIfCancelled(Func<bool> isCancellationRequested)
        {
            if (isCancellationRequested != null && isCancellationRequested()) throw new OperationCanceledException();
        }

        private sealed class CandidateText
        {
            public string ExportText;
            public int EndIndex;
            public bool ReconstructedDelimiters;
        }

        private static bool TryExtract(string text, int start, out CandidateText candidate)
        {
            candidate = null;
            int position = start;
            int records = 0;
            int dataRecords = 0;
            bool sawEof = false;
            bool reconstructed = false;
            StringBuilder builder = new StringBuilder();

            while (position < text.Length && text[position] == ':' && records < 1000000)
            {
                if (position + 11 > text.Length) break;
                int count;
                if (!TryHexByte(text, position + 1, out count)) break;
                int recordLength = 11 + count * 2;
                if (position + recordLength > text.Length) break;
                bool allHex = true;
                for (int i = position + 1; i < position + recordLength; i++)
                {
                    if (!IsHex(text[i])) { allHex = false; break; }
                }
                if (!allHex) break;

                int type;
                if (!TryHexByte(text, position + 7, out type)) break;
                builder.Append(text, position, recordLength);
                records++;
                if (type == 0) dataRecords++;
                position += recordLength;

                string delimiter = ReadDelimiter(text, ref position);
                if (delimiter.Length > 0) builder.Append(delimiter);
                else if (position < text.Length && text[position] == ':')
                {
                    builder.Append("\r\n");
                    reconstructed = true;
                }

                if (type == 1)
                {
                    sawEof = true;
                    break;
                }
                if (position >= text.Length || text[position] != ':') break;
            }

            if (records < MinimumRecords || dataRecords == 0 || !sawEof) return false;
            candidate = new CandidateText { ExportText = builder.ToString(), EndIndex = position, ReconstructedDelimiters = reconstructed };
            return true;
        }

        private static string ReadDelimiter(string text, ref int position)
        {
            int start = position;
            if (position < text.Length && text[position] == '\r')
            {
                position++;
                if (position < text.Length && text[position] == '\n') position++;
            }
            else if (position < text.Length && text[position] == '\n') position++;
            return text.Substring(start, position - start);
        }

        private static bool TryHexByte(string text, int index, out int value)
        {
            value = 0;
            if (index < 0 || index > text.Length - 2 || !IsHex(text[index]) || !IsHex(text[index + 1])) return false;
            return Int32.TryParse(text.Substring(index, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);
        }

        private static bool IsHex(char c)
        {
            return (c >= '0' && c <= '9') || (c >= 'A' && c <= 'F') || (c >= 'a' && c <= 'f');
        }
    }
}
