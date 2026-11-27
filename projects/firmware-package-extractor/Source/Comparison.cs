using System;
using System.Collections.Generic;

namespace RadtelFirmwareExtractor
{
    internal static class HexComparer
    {
        public static ComparisonResult Compare(HexParseResult left, HexParseResult right, int differenceLimit)
        {
            if (left == null || right == null) throw new ArgumentNullException();
            ComparisonResult result = new ComparisonResult();
            SortedSet<uint> addresses = new SortedSet<uint>();
            foreach (uint address in left.Memory.Keys) addresses.Add(address);
            foreach (uint address in right.Memory.Keys) addresses.Add(address);
            foreach (uint address in addresses)
            {
                bool hasLeft = left.Memory.ContainsKey(address);
                bool hasRight = right.Memory.ContainsKey(address);
                if (hasLeft && hasRight)
                {
                    if (left.Memory[address] == right.Memory[address]) result.EqualBytes++;
                    else
                    {
                        result.DifferentBytes++;
                        AddDifference(result, differenceLimit, "0x" + address.ToString("X8") + ": " + left.Memory[address].ToString("X2") + " -> " + right.Memory[address].ToString("X2"));
                    }
                }
                else if (hasLeft)
                {
                    result.OnlyLeftBytes++;
                    AddDifference(result, differenceLimit, "0x" + address.ToString("X8") + ": only candidate (" + left.Memory[address].ToString("X2") + ")");
                }
                else
                {
                    result.OnlyRightBytes++;
                    AddDifference(result, differenceLimit, "0x" + address.ToString("X8") + ": only reference (" + right.Memory[address].ToString("X2") + ")");
                }
            }
            return result;
        }

        private static void AddDifference(ComparisonResult result, int limit, string text)
        {
            if (result.FirstDifferences.Count < Math.Max(0, limit)) result.FirstDifferences.Add(text);
        }
    }
}
