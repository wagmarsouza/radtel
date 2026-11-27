# Extraction methods

The first release performs raw static scans over the PE byte stream in three representations: ASCII, UTF-16LE at even alignment, and UTF-16LE at odd alignment. A candidate begins only when complete Intel HEX record lengths can be followed through at least one data record and an EOF record.

Concatenated records are supported because the known updater stores records without line separators. In that case the extractor inserts CRLF delimiters in the exported textual representation and records this transformation in the provenance report. Record bytes, order, addresses, and checksums are not changed.

Candidates are deduplicated by SHA-256. Each candidate is subsequently parsed by the independent Intel HEX validator before display or export.
