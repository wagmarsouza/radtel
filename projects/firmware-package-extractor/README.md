# Radtel RT-1000 / RT-1000 Pro Firmware Package Extractor

A portable Windows 11 application that performs static, offline analysis of updater executables and recovers coherent embedded Intel HEX candidates without executing the input package.

[Português (Brasil)](README.pt-BR.md)

## Features

- Static PE inspection: architecture, CLR header, sections, hashes, overlay, and certificate-table presence.
- Raw ASCII and UTF-16LE scanning for complete Intel HEX record sequences.
- Multiple-candidate listing with exact source offset, region, encoding, SHA-256, record count, memory range, and validation result.
- Intel HEX types 00–05 with checksum, EOF, overlap, duplicate, gap, length, and address validation.
- Exact logical extraction with a provenance report and JSON manifest.
- Memory-map comparison against an external HEX file.
- Easy Intel HEX → BIN conversion with explicit, explained gap filling.
- Easy BIN → Intel HEX conversion with an RT-1000 recommended address profile, an advanced custom address, valid checksums, and automatic output validation.
- PT-BR and English builds; the language can also be changed inside the interface.
- No COM-port, upload, telemetry, internet, or input-execution functionality.

## Safety boundary

The selected EXE is opened for read-only static analysis. The program does not call `Assembly.Load`, `LoadLibrary`, or `Process.Start` on the package or on embedded content. Input size is limited to 256 MiB and all PE offsets are bounds-checked.

## Private validation result

The known private test package was identified as x86 PE32 with a CLR header. One valid UTF-16LE Intel HEX candidate was found in the `.text` section at file offset `0x148BE`: 15,300 records and 244,700 data bytes. Its logical memory map differs from the external reference HEX at exactly two byte addresses. Neither the package nor the extracted firmware is published.

## Build

```powershell
& .\projects\firmware-package-extractor\Build.ps1
```

Outputs:

- `Release/Radtel_RT-1000_Firmware_Package_Extractor_PT-BR.exe`
- `Release/Radtel_RT-1000_Firmware_Package_Extractor_EN.exe`
- `Release/SHA256SUMS.txt`

## Tests

```powershell
& .\projects\firmware-package-extractor\Tests\Run-Tests.ps1
```

The public suite uses synthetic fixtures and never depends on or publishes the manufacturer package.

## Known limitations

Encrypted, obfuscated, or compressed firmware is not decrypted or bypassed. The current release detects uncompressed coherent Intel HEX text in ASCII or UTF-16LE. See [Known limitations](Documentation/KnownLimitations.md).

## License and trademarks

New source code is covered by the repository MIT license. Radtel and product names are trademarks of their respective owners. This independent project is not affiliated with or endorsed by Radtel.
