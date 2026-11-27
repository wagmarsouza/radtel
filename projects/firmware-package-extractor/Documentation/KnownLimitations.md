# Known limitations

- The extractor currently recognizes complete uncompressed Intel HEX sequences stored as ASCII or UTF-16LE.
- It does not decrypt, deobfuscate, unpack, or bypass protected firmware.
- Certificate-table presence is reported statically; trust-chain validation is not performed.
- Extraction proves only that coherent Intel HEX content exists in the package. It does not prove model, board-revision, or bootloader compatibility.
- BIN files contain no inherent load address. BIN → HEX therefore uses an explicit profile or user-supplied address and records that decision.
- HEX → BIN must represent address gaps with bytes; the selected fill value is recorded in the conversion report.
- The 256 MiB input and output limits are intentional protections against malformed or hostile files.
