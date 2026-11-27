using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace RadtelFirmwareExtractor
{
    internal static class IntelHexParser
    {
        public static HexParseResult ParseBytes(byte[] bytes, string sourceName)
        {
            string text = Encoding.ASCII.GetString(bytes ?? new byte[0]);
            HexParseResult result = ParseText(text, sourceName);
            result.ContentSha256 = Sha256(bytes ?? new byte[0]);
            result.TextSize = bytes == null ? 0 : bytes.LongLength;
            return result;
        }

        public static HexParseResult ParseText(string text, string sourceName)
        {
            HexParseResult result = new HexParseResult();
            result.SourceName = sourceName;
            if (String.IsNullOrEmpty(text))
            {
                Error(result, "EMPTY", 0, "No Intel HEX content was supplied.");
                return result;
            }

            string[] lines = Regex.Split(text, "\\r\\n|\\n|\\r");
            uint addressBase = 0;
            bool eofSeen = false;
            int eofCount = 0;
            bool usedSegmentAddressing = false;
            bool usedLinearAddressing = false;

            for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++)
            {
                int lineNumber = lineIndex + 1;
                string line = lines[lineIndex].Trim();
                if (line.Length == 0)
                {
                    if (lineIndex != lines.Length - 1) Warning(result, "EMPTY_LINE", lineNumber, "Empty line ignored.");
                    continue;
                }
                if (eofSeen)
                {
                    Error(result, "AFTER_EOF", lineNumber, "Record found after EOF.");
                    continue;
                }
                if (line[0] != ':')
                {
                    Error(result, "MISSING_COLON", lineNumber, "Record does not start with ':'.");
                    continue;
                }

                string hex = line.Substring(1);
                if ((hex.Length & 1) != 0 || !Regex.IsMatch(hex, "\\A[0-9A-Fa-f]+\\z"))
                {
                    Error(result, "BAD_HEX", lineNumber, "Invalid hexadecimal characters or odd length.");
                    continue;
                }

                byte[] record;
                try
                {
                    record = new byte[hex.Length / 2];
                    for (int i = 0; i < record.Length; i++)
                        record[i] = byte.Parse(hex.Substring(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                }
                catch (Exception)
                {
                    Error(result, "BAD_HEX", lineNumber, "Record conversion failed.");
                    continue;
                }

                if (record.Length < 5)
                {
                    Error(result, "TRUNCATED", lineNumber, "Record is shorter than the Intel HEX header and checksum.");
                    continue;
                }

                int count = record[0];
                if (record.Length != count + 5)
                {
                    Error(result, "BAD_LENGTH", lineNumber, "Declared " + count + " data bytes; found " + (record.Length - 5) + ".");
                    continue;
                }

                int checksum = 0;
                for (int i = 0; i < record.Length; i++) checksum = (checksum + record[i]) & 0xFF;
                if (checksum != 0)
                {
                    Error(result, "BAD_CHECKSUM", lineNumber, "Intel HEX checksum is invalid.");
                    continue;
                }

                result.RecordCount++;
                ushort offset = (ushort)((record[1] << 8) | record[2]);
                byte type = record[3];
                byte[] data = new byte[count];
                Buffer.BlockCopy(record, 4, data, 0, count);

                if (type == 0x00)
                {
                    result.DataRecordCount++;
                    ulong absoluteStart = (ulong)addressBase + offset;
                    ulong absoluteEnd = absoluteStart + (ulong)Math.Max(0, count - 1);
                    if (absoluteEnd > uint.MaxValue)
                    {
                        Error(result, "ADDRESS_OVERFLOW", lineNumber, "Effective address exceeds 32 bits.");
                        continue;
                    }
                    for (int i = 0; i < count; i++)
                    {
                        uint address = checked((uint)(absoluteStart + (uint)i));
                        if (result.Memory.ContainsKey(address))
                            Error(result, "OVERLAP", lineNumber, "Duplicate address 0x" + address.ToString("X8") + ".");
                        else
                            result.Memory.Add(address, data[i]);
                    }
                }
                else if (type == 0x01)
                {
                    if (count != 0 || offset != 0) Error(result, "BAD_EOF", lineNumber, "EOF must have zero length and address.");
                    eofSeen = true;
                    eofCount++;
                    result.HasEof = true;
                }
                else if (type == 0x02)
                {
                    if (count != 2 || offset != 0) Error(result, "BAD_TYPE02", lineNumber, "Invalid Extended Segment Address record.");
                    else { addressBase = (uint)(((data[0] << 8) | data[1]) << 4); usedSegmentAddressing = true; }
                }
                else if (type == 0x03)
                {
                    if (count != 4 || offset != 0) Error(result, "BAD_TYPE03", lineNumber, "Invalid Start Segment Address record.");
                    else result.StartSegmentAddress = ((uint)((data[0] << 8) | data[1]) << 4) + (uint)((data[2] << 8) | data[3]);
                }
                else if (type == 0x04)
                {
                    if (count != 2 || offset != 0) Error(result, "BAD_TYPE04", lineNumber, "Invalid Extended Linear Address record.");
                    else { addressBase = (uint)(((data[0] << 8) | data[1]) << 16); usedLinearAddressing = true; }
                }
                else if (type == 0x05)
                {
                    if (count != 4 || offset != 0) Error(result, "BAD_TYPE05", lineNumber, "Invalid Start Linear Address record.");
                    else result.StartLinearAddress = ((uint)data[0] << 24) | ((uint)data[1] << 16) | ((uint)data[2] << 8) | data[3];
                }
                else
                    Error(result, "UNSUPPORTED_TYPE", lineNumber, "Record type 0x" + type.ToString("X2") + ".");
            }

            if (!result.HasEof) Error(result, "MISSING_EOF", 0, "EOF record is missing.");
            if (eofCount > 1) Error(result, "MULTIPLE_EOF", 0, "More than one EOF record was found.");
            if (usedSegmentAddressing && usedLinearAddressing) Warning(result, "MIXED_ADDRESSING", 0, "Segmented and linear addressing are both present.");
            if (result.Memory.Count == 0)
            {
                Error(result, "NO_DATA", 0, "No data record was found.");
                return result;
            }

            result.DataByteCount = result.Memory.Count;
            result.StartAddress = result.Memory.First().Key;
            result.EndAddress = result.Memory.Last().Key;
            BuildSegments(result);
            return result;
        }

        private static void BuildSegments(HexParseResult result)
        {
            uint start = 0, previous = 0;
            bool first = true;
            foreach (uint address in result.Memory.Keys)
            {
                if (first) { start = previous = address; first = false; }
                else if (address != previous + 1)
                {
                    result.Segments.Add(new MemorySegment { Start = start, End = previous });
                    Warning(result, "GAP", 0, "0x" + (previous + 1).ToString("X8") + "–0x" + (address - 1).ToString("X8") + ".");
                    start = previous = address;
                }
                else previous = address;
            }
            if (!first) result.Segments.Add(new MemorySegment { Start = start, End = previous });
        }

        private static void Error(HexParseResult result, string code, int line, string detail)
        {
            result.Errors.Add(new HexIssue { Code = code, Line = line, Detail = detail });
        }

        private static void Warning(HexParseResult result, string code, int line, string detail)
        {
            result.Warnings.Add(new HexIssue { Code = code, Line = line, Detail = detail });
        }

        public static string Sha256(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "");
        }
    }
}
