using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RadtelFirmwareExtractor
{
    internal sealed class BinaryConversionResult
    {
        public byte[] Bytes;
        public uint BaseAddress;
        public uint EndAddress;
        public byte FillByte;
        public int FilledGapBytes;
    }

    internal static class HexBinConverter
    {
        public const int MaximumBinarySize = 256 * 1024 * 1024;

        public static BinaryConversionResult HexToBinary(HexParseResult hex, byte fillByte)
        {
            if (hex == null || !hex.IsValid) throw new ArgumentException("A valid Intel HEX input is required.");
            ulong length64 = (ulong)hex.EndAddress.Value - hex.StartAddress.Value + 1UL;
            if (length64 > MaximumBinarySize) throw new InvalidOperationException("Converted binary exceeds the 256 MiB safety limit.");
            byte[] output = new byte[(int)length64];
            for (int i = 0; i < output.Length; i++) output[i] = fillByte;
            foreach (KeyValuePair<uint, byte> value in hex.Memory) output[value.Key - hex.StartAddress.Value] = value.Value;
            return new BinaryConversionResult
            {
                Bytes = output,
                BaseAddress = hex.StartAddress.Value,
                EndAddress = hex.EndAddress.Value,
                FillByte = fillByte,
                FilledGapBytes = output.Length - hex.Memory.Count
            };
        }

        public static string BinaryToHex(byte[] binary, uint baseAddress, int recordSize)
        {
            if (binary == null || binary.Length == 0) throw new ArgumentException("Binary input is empty.");
            if (binary.Length > MaximumBinarySize) throw new InvalidOperationException("Binary input exceeds the 256 MiB safety limit.");
            if (recordSize < 1 || recordSize > 255) throw new ArgumentOutOfRangeException("recordSize");
            ulong last = (ulong)baseAddress + (ulong)binary.Length - 1UL;
            if (last > uint.MaxValue) throw new InvalidOperationException("Binary range exceeds the 32-bit Intel HEX address space.");

            StringBuilder text = new StringBuilder();
            uint currentUpper = uint.MaxValue;
            int position = 0;
            while (position < binary.Length)
            {
                uint address = checked(baseAddress + (uint)position);
                uint upper = address >> 16;
                if (upper != currentUpper)
                {
                    currentUpper = upper;
                    text.AppendLine(Record(0, 0x04, new byte[] { (byte)(upper >> 8), (byte)upper }));
                }
                int untilBoundary = 0x10000 - (int)(address & 0xFFFF);
                int count = Math.Min(recordSize, Math.Min(binary.Length - position, untilBoundary));
                byte[] data = new byte[count];
                Buffer.BlockCopy(binary, position, data, 0, count);
                text.AppendLine(Record((int)(address & 0xFFFF), 0x00, data));
                position += count;
            }
            text.AppendLine(Record(0, 0x01, new byte[0]));
            return text.ToString();
        }

        private static string Record(int address, int type, byte[] data)
        {
            List<byte> bytes = new List<byte>();
            bytes.Add((byte)data.Length);
            bytes.Add((byte)(address >> 8));
            bytes.Add((byte)address);
            bytes.Add((byte)type);
            bytes.AddRange(data);
            int sum = 0;
            foreach (byte value in bytes) sum = (sum + value) & 0xFF;
            bytes.Add((byte)((256 - sum) & 0xFF));
            StringBuilder line = new StringBuilder(1 + bytes.Count * 2);
            line.Append(':');
            foreach (byte value in bytes) line.Append(value.ToString("X2", CultureInfo.InvariantCulture));
            return line.ToString();
        }
    }
}
