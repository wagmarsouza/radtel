# Radtel RT-1000 / RT-1000 Pro Universal Firmware Uploader

A portable Windows 11 application that validates external Intel HEX firmware, simulates the complete upload flow, and preserves the serial protocol recovered from Radtel's original .NET updater.

> **Hardware warning:** only offline validation and simulation have been tested. No physical radio was flashed during development. A failed firmware update can make a radio unusable.

[Português (Brasil)](README.pt-BR.md)

## Features

- External Intel HEX file selection.
- Strict support for record types 00, 01, 02, 03, 04, and 05.
- Syntax, length, checksum, EOF, overlap, duplicate-address, gap, and memory-range checks.
- Firmware metadata, SHA-256, effective binary size, address range, and segment reporting.
- Offline validation that never opens a COM port.
- In-memory dry run with normal, timeout/retry, unexpected-response, and interruption scenarios.
- Explicit COM-port selection and confirmation before real mode.
- Real-time progress and exportable logs.
- No installer, service, telemetry, internet access, or administrator requirement.

## Safety policy

Real mode remains disabled until the Intel HEX file is internally valid, its data is contiguous from `0x08002800` through at most `0x0803FFFF` (251,904 bytes), the initial Cortex-M vectors are plausible, and a COM port is selected explicitly. Shorter images retain the original writer's zero-fill behavior.

There is no “ignore safety checks” option. The real transport aborts on timeout or an unexpected response and does not retry critical commands automatically.

## Download

Use the [uploader-v1.3.0 release](https://github.com/wagmarsouza/radtel/releases/tag/uploader-v1.3.0) and choose:

- `Radtel_RT-1000_Universal_Uploader_PT-BR.exe`
- `Radtel_RT-1000_Universal_Uploader_EN.exe`

Verify the selected file against `SHA256SUMS.txt`.

## Included test firmware

The repository includes only `Firmware/V1_23_261016_TESTE.hex` for reproducible offline tests. No other radio firmware, original updater, dump, or decompiled manufacturer source is published.

## Build

Requirements: Windows 11, Visual Studio 2022 or the .NET Framework C# compiler, and .NET Framework 4.x.

```powershell
& .\projects\universal-uploader\Build-All.ps1
```

Both PT-BR and English executables are written to `projects\universal-uploader\Release`.

## Tests

```powershell
& .\projects\universal-uploader\Run-All-Tests.ps1
```

Each language suite includes boundary tests and never opens a serial port.

## Verified protocol facts

- 115200 baud, 8N1, DTR enabled.
- Three CONNECT exchanges, followed by UPDATE.
- 246 packets containing 1,024 payload bytes each.
- Original packet checksum and zero-fill behavior preserved.
- No verified identify, readback, explicit erase, signature, or final-block ACK command exists in the original application.

See [Protocol](Documentation-English/Protocol.md), [Memory map](Documentation-English/MemoryMap.md), and [Known limitations](Documentation-English/KnownLimitations.md).

## Trademarks and responsibility

Obtain official firmware from [Radtel's download page](https://www.radtels.com/pages/software-download). Radtel and the product names are trademarks of their respective owners. This independent project is not affiliated with or endorsed by Radtel.

## License

New source code is licensed under the [MIT License](../../LICENSE). Firmware and third-party software are not covered by this license.
