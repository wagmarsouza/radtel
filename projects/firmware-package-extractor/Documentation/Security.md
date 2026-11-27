# Security model

The extractor treats every input as untrusted. It uses bounded static byte parsing and never loads the package as an assembly or native library. PE offsets, section ranges, record sizes, and converted address ranges are checked before access or allocation.

Private paths are omitted from JSON manifests. Output names are sanitized, existing primary outputs require confirmation, and sibling reports receive a timestamp rather than being silently replaced.

Report security problems through the repository security policy. Do not attach proprietary updater packages or firmware to public issues.
