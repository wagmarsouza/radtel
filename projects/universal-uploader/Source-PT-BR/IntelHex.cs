using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace RadtelUniversalUploader
{
    internal sealed class MemorySegment
    {
        public uint Start;
        public uint End;
        public int Length { get { return checked((int)(End - Start + 1)); } }
    }

    internal sealed class HexParseResult
    {
        public string FilePath;
        public string FileName;
        public long FileSize;
        public string FileSha256;
        public int RecordCount;
        public int DataRecordCount;
        public int DataByteCount;
        public uint? StartAddress;
        public uint? EndAddress;
        public uint? StartLinearAddress;
        public uint? StartSegmentAddress;
        public bool HasEof;
        public readonly SortedDictionary<uint, byte> Memory = new SortedDictionary<uint, byte>();
        public readonly List<MemorySegment> Segments = new List<MemorySegment>();
        public readonly List<string> Errors = new List<string>();
        public readonly List<string> Warnings = new List<string>();
        public string DetectedVersion;
        public string DetectedDate;
        public string ProtocolImageSha256;
        public byte[] ProtocolImage;

        public bool IsValid { get { return Errors.Count == 0 && HasEof && DataByteCount > 0; } }
    }

    internal static class IntelHexParser
    {
        public const uint ProtocolStart = 0x08002800;
        public const uint ProtocolEnd = 0x0803FFFF;
        public const int ProtocolImageLength = 251904;

        public static HexParseResult Parse(string path)
        {
            HexParseResult result = new HexParseResult();
            result.FilePath = Path.GetFullPath(path);
            result.FileName = Path.GetFileName(path);
            byte[] fileBytes = File.ReadAllBytes(path);
            result.FileSize = fileBytes.LongLength;
            result.FileSha256 = Sha256(fileBytes);

            if (fileBytes.Length == 0)
            {
                result.Errors.Add("O arquivo está vazio.");
                return result;
            }

            string[] lines;
            try
            {
                lines = File.ReadAllLines(path, Encoding.ASCII);
            }
            catch (Exception ex)
            {
                result.Errors.Add("Não foi possível ler o arquivo: " + ex.Message);
                return result;
            }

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
                    result.Warnings.Add("Linha " + lineNumber + ": linha vazia ignorada.");
                    continue;
                }
                if (eofSeen)
                {
                    result.Errors.Add("Linha " + lineNumber + ": registro encontrado após EOF.");
                    continue;
                }
                if (line[0] != ':')
                {
                    result.Errors.Add("Linha " + lineNumber + ": o registro não começa com ':'.");
                    continue;
                }
                string hex = line.Substring(1);
                if ((hex.Length & 1) != 0 || !Regex.IsMatch(hex, "\\A[0-9A-Fa-f]+\\z"))
                {
                    result.Errors.Add("Linha " + lineNumber + ": caracteres hexadecimais ou comprimento inválidos.");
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
                    result.Errors.Add("Linha " + lineNumber + ": falha ao converter o registro hexadecimal.");
                    continue;
                }
                if (record.Length < 5)
                {
                    result.Errors.Add("Linha " + lineNumber + ": registro truncado.");
                    continue;
                }

                int count = record[0];
                if (record.Length != count + 5)
                {
                    result.Errors.Add("Linha " + lineNumber + ": byte count declara " + count + " bytes, mas o registro possui " + (record.Length - 5) + ".");
                    continue;
                }
                int checksum = 0;
                for (int i = 0; i < record.Length; i++) checksum = (checksum + record[i]) & 0xFF;
                if (checksum != 0)
                {
                    result.Errors.Add("Linha " + lineNumber + ": checksum Intel HEX inválido.");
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
                        result.Errors.Add("Linha " + lineNumber + ": endereço efetivo excede 32 bits.");
                        continue;
                    }
                    for (int i = 0; i < count; i++)
                    {
                        uint address = checked((uint)(absoluteStart + (uint)i));
                        if (result.Memory.ContainsKey(address))
                        {
                            result.Errors.Add("Linha " + lineNumber + ": endereço duplicado/sobreposto em 0x" + address.ToString("X8") + ".");
                        }
                        else
                        {
                            result.Memory.Add(address, data[i]);
                        }
                    }
                }
                else if (type == 0x01)
                {
                    if (count != 0 || offset != 0)
                        result.Errors.Add("Linha " + lineNumber + ": EOF deve ter tamanho e endereço zero.");
                    eofSeen = true;
                    eofCount++;
                    result.HasEof = true;
                }
                else if (type == 0x02)
                {
                    if (count != 2 || offset != 0)
                        result.Errors.Add("Linha " + lineNumber + ": Extended Segment Address inválido.");
                    else
                    {
                        addressBase = (uint)(((data[0] << 8) | data[1]) << 4);
                        usedSegmentAddressing = true;
                    }
                }
                else if (type == 0x03)
                {
                    if (count != 4 || offset != 0)
                        result.Errors.Add("Linha " + lineNumber + ": Start Segment Address inválido.");
                    else
                    {
                        uint cs = (uint)((data[0] << 8) | data[1]);
                        uint ip = (uint)((data[2] << 8) | data[3]);
                        result.StartSegmentAddress = (cs << 4) + ip;
                    }
                }
                else if (type == 0x04)
                {
                    if (count != 2 || offset != 0)
                        result.Errors.Add("Linha " + lineNumber + ": Extended Linear Address inválido.");
                    else
                    {
                        addressBase = (uint)(((data[0] << 8) | data[1]) << 16);
                        usedLinearAddressing = true;
                    }
                }
                else if (type == 0x05)
                {
                    if (count != 4 || offset != 0)
                        result.Errors.Add("Linha " + lineNumber + ": Start Linear Address inválido.");
                    else
                        result.StartLinearAddress = ((uint)data[0] << 24) | ((uint)data[1] << 16) | ((uint)data[2] << 8) | data[3];
                }
                else
                {
                    result.Errors.Add("Linha " + lineNumber + ": tipo de registro 0x" + type.ToString("X2") + " não suportado.");
                }
            }

            if (!result.HasEof) result.Errors.Add("Registro EOF ausente.");
            if (eofCount > 1) result.Errors.Add("Mais de um registro EOF encontrado.");
            if (usedSegmentAddressing && usedLinearAddressing)
                result.Warnings.Add("O arquivo mistura endereçamento segmentado e linear; endereços efetivos foram respeitados.");
            if (result.Memory.Count == 0)
            {
                result.Errors.Add("Nenhum registro de dados foi encontrado.");
                return result;
            }

            result.DataByteCount = result.Memory.Count;
            result.StartAddress = result.Memory.First().Key;
            result.EndAddress = result.Memory.Last().Key;
            BuildSegments(result);
            DetectMetadata(result);
            BuildProtocolImage(result);
            return result;
        }

        private static void BuildSegments(HexParseResult result)
        {
            uint start = 0, previous = 0;
            bool first = true;
            foreach (uint address in result.Memory.Keys)
            {
                if (first)
                {
                    start = previous = address;
                    first = false;
                }
                else if (address != previous + 1)
                {
                    result.Segments.Add(new MemorySegment { Start = start, End = previous });
                    result.Warnings.Add("Lacuna de 0x" + (previous + 1).ToString("X8") + " a 0x" + (address - 1).ToString("X8") + ".");
                    start = address;
                    previous = address;
                }
                else previous = address;
            }
            if (!first) result.Segments.Add(new MemorySegment { Start = start, End = previous });
        }

        private static void BuildProtocolImage(HexParseResult result)
        {
            byte[] image = new byte[ProtocolImageLength]; // zero-fill is the verified original behavior
            foreach (KeyValuePair<uint, byte> pair in result.Memory)
            {
                if (pair.Key < ProtocolStart || pair.Key > ProtocolEnd) continue;
                image[pair.Key - ProtocolStart] = pair.Value;
            }
            result.ProtocolImage = image;
            result.ProtocolImageSha256 = Sha256(image);
        }

        private static void DetectMetadata(HexParseResult result)
        {
            byte[] bytes = result.Memory.Values.ToArray();
            string ascii = Encoding.ASCII.GetString(bytes);
            Match version = Regex.Match(ascii, @"VER\s*:\s*(V[0-9]+(?:\.[0-9]+)+)", RegexOptions.IgnoreCase);
            Match date = Regex.Match(ascii, @"DATE\s*:\s*([0-9]{4}-[0-9]{2}-[0-9]{2})", RegexOptions.IgnoreCase);
            if (version.Success) result.DetectedVersion = version.Groups[1].Value;
            if (date.Success) result.DetectedDate = date.Groups[1].Value;
        }

        public static string Sha256(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
            {
                return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "");
            }
        }
    }
}
