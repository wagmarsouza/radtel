using System;
using System.Collections.Generic;

namespace RadtelFirmwareExtractor
{
    internal sealed class HexIssue
    {
        public string Code;
        public int Line;
        public string Detail;

        public override string ToString()
        {
            return (Line > 0 ? "Line " + Line + ": " : "") + Code + (String.IsNullOrEmpty(Detail) ? "" : " — " + Detail);
        }
    }

    internal sealed class MemorySegment
    {
        public uint Start;
        public uint End;
        public int Length { get { return checked((int)(End - Start + 1)); } }
    }

    internal sealed class HexParseResult
    {
        public string SourceName;
        public string ContentSha256;
        public long TextSize;
        public int RecordCount;
        public int DataRecordCount;
        public int DataByteCount;
        public bool HasEof;
        public uint? StartAddress;
        public uint? EndAddress;
        public uint? StartLinearAddress;
        public uint? StartSegmentAddress;
        public readonly SortedDictionary<uint, byte> Memory = new SortedDictionary<uint, byte>();
        public readonly List<MemorySegment> Segments = new List<MemorySegment>();
        public readonly List<HexIssue> Errors = new List<HexIssue>();
        public readonly List<HexIssue> Warnings = new List<HexIssue>();
        public bool IsValid { get { return Errors.Count == 0 && HasEof && DataByteCount > 0; } }
    }

    internal sealed class PeSectionInfo
    {
        public string Name;
        public uint VirtualAddress;
        public uint VirtualSize;
        public uint RawOffset;
        public uint RawSize;
        public string Sha256;
    }

    internal sealed class PeAnalysisResult
    {
        public bool IsPortableExecutable;
        public string Error;
        public string Architecture;
        public bool HasClrHeader;
        public uint ClrRva;
        public uint ClrSize;
        public bool HasCertificateTable;
        public uint CertificateOffset;
        public uint CertificateSize;
        public long FileSize;
        public string FileSha256;
        public uint PeTimestamp;
        public long OverlayOffset;
        public long OverlaySize;
        public readonly List<PeSectionInfo> Sections = new List<PeSectionInfo>();

        public string RegionForOffset(long offset)
        {
            foreach (PeSectionInfo section in Sections)
            {
                long start = section.RawOffset;
                long end = start + section.RawSize;
                if (offset >= start && offset < end) return "PE section " + section.Name;
            }
            if (OverlaySize > 0 && offset >= OverlayOffset) return "PE overlay";
            return "PE headers or metadata";
        }
    }

    internal sealed class FirmwareCandidate
    {
        public int Id;
        public long FileOffset;
        public string EncodingName;
        public string Region;
        public string ExtractionMethod;
        public string Transformation;
        public string ExportText;
        public byte[] ExportBytes;
        public HexParseResult Hex;
    }

    internal sealed class PackageAnalysisResult
    {
        public string PackagePath;
        public string PackageName;
        public PeAnalysisResult Pe;
        public readonly List<FirmwareCandidate> Candidates = new List<FirmwareCandidate>();
        public DateTime AnalyzedAtUtc;
    }

    internal sealed class ComparisonResult
    {
        public int EqualBytes;
        public int DifferentBytes;
        public int OnlyLeftBytes;
        public int OnlyRightBytes;
        public readonly List<string> FirstDifferences = new List<string>();
        public bool LogicalEqual { get { return DifferentBytes == 0 && OnlyLeftBytes == 0 && OnlyRightBytes == 0; } }
    }
}
