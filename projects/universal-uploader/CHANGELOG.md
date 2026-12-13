# Changelog

## 1.3.0 — 2026-12-13

- Accept contiguous Intel HEX application data from `0x08002800` through `0x0803FFFF`, up to the original writer's 251,904-byte image.
- Preserve zero-fill for shorter files and the original 246-block serial sequence.
- Add boundary tests for the first byte beyond OEM, the final byte of the image, an out-of-range byte, and gaps; 21/21 tests pass in each language.
- Keep the radio-resident bootloader unchanged. The RT-1000 Pro MCU marking supplied by the owner identifies an AT32F423RCT7-7; its 256 KB internal Flash ends at `0x0803FFFF`, exactly where the 246-block writer image ends.

## 1.2.0 — 2026-11-27

- Moved the uploader into the shared Radtel tools repository structure.
- Added complete PT-BR and English release builds.
- Added combined build, checksum, and test entry points.
- Confirmed 17/17 tests in each language and visually inspected both interfaces.

## 1.1.0 — 2026-11-27

- Added a fully English user interface and English runtime diagnostics.
- Added English build and test scripts.
- Added English user, protocol, memory-map, and limitation documentation.
- Prepared a public GitHub repository that excludes private reverse-engineering material and unapproved firmware binaries.
- Preserved the Portuguese build separately.
- English build passed all 17 automated tests and visual inspection.

## 1.0.0 — 2026-11-24

- Implemented strict Intel HEX parsing and compatibility checks.
- Implemented offline validation and in-memory dry run.
- Preserved the verified Radtel serial update sequence.
- Added real-time logs, progress reporting, and explicit safety gates.
- Completed 17 automated tests and Windows 11 visual verification.
