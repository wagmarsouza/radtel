# RT-1000 Pro — full serial capture

[Português (Brasil)](README.pt-BR.md) · [Memory map and measured contents](MAPA_DUMP_COMPLETO.md) · [Checksums](manifest.json)

This is a capture from one RT-1000 Pro, made on 2026-12-21/22 through the maintenance loader and COM3 at 115200 baud. The 12 `.bin` files are the **12 recorded outputs**; `boot_memory_slice_1FFFC000.bin` duplicates a section of `boot_memory_artery.bin`. The three `.csv` files decode peripheral snapshots. The manifest lists the size, address, command and SHA-256 for each capture.

| File | Address or source | Bytes | Meaning |
|---|---|---:|---|
| [`flash_interna_mcu.bin`](flash_interna_mcu.bin) | `0x08000000–0x0803FFFF` | 262,144 | Entire 256 KB MCU main flash: radio bootloader and the application **with the dump loader installed**. This is not an untouched OEM image. |
| [`chip_spi_externo.bin`](chip_spi_externo.bin) | offset `0x000000–0x3FFFFF` | 4,194,304 | Entire external SPI flash, including calibration, channels, settings and resources. |
| [`ram.bin`](ram.bin) | `0x20000000–0x2000BFFF` | 49,152 | MCU SRAM snapshot at capture time. |
| [`boot_memory_artery.bin`](boot_memory_artery.bin) | `0x1FFFA400–0x1FFFF3FF` | 20,480 | Separate AT32 boot memory. |
| [`user_system_data.bin`](user_system_data.bin) | `0x1FFFF800–0x1FFFF9FF` | 512 | AT32 user/system data. |
| [`device_flash_size.bin`](device_flash_size.bin) | `0x1FFFF7E0` | 2 | MCU flash size field: 256 KB. |
| [`device_uid.bin`](device_uid.bin) | `0x1FFFF7E8` | 12 | Unique MCU identifier from this particular radio. |
| [`boot_memory_slice_1FFFC000.bin`](boot_memory_slice_1FFFC000.bin) | `0x1FFFC000–0x1FFFC3FF` | 1,024 | Redundant boot-memory slice, retained as originally captured. |
| [`spi_jedec_id.bin`](spi_jedec_id.bin) | SPI JEDEC `0x9F` | 3 | External flash ID `c8 40 16`. |
| [`rtc_bpr.bin`](rtc_bpr.bin) | `0x40002850–0x4000289F` | 80 | 20 RTC backup registers, all zero in this capture. |
| [`mcu_peripheral_regs.bin`](mcu_peripheral_regs.bin) | selected MMIO registers | 464 | 58 address/value pairs for MCU peripherals; see [CSV](mcu_peripheral_regs.csv). |
| [`bk4819_regs.bin`](bk4819_regs.bin) | BK4819 registers `0x00–0x7F` | 256 | 128 16-bit registers; see [CSV](bk4819_regs.csv). |

The snapshot was taken across multiple commands; it is **not atomic**. The SPI flash includes this radio's settings, channels and calibration, and the package includes its unique MCU ID. Treat the raw data as belonging to this particular device. The Si4732 and GPS module have separate internal firmware; their firmware was **not** read by these commands.

## Other files

- [`manifest.json`](manifest.json) has the capture metadata and SHA-256 checksums. The unrelated local `modes11_combo` builds were omitted from this publication.
- [`MAPA_DUMP_COMPLETO.md`](MAPA_DUMP_COMPLETO.md) maps MCU and external SPI regions and records corrections to the first capture labels.
- [`ROTEIRO_DUMP_PERIFERICOS_RT1000.md`](ROTEIRO_DUMP_PERIFERICOS_RT1000.md) documents the peripheral capture.
- [`dump_rt1000_serial.py`](dump_rt1000_serial.py) and [`dump_perifericos_rt1000.py`](dump_perifericos_rt1000.py) are the PC capture scripts. [`fontloader_rt1000_extradump.c`](fontloader_rt1000_extradump.c), [`build_fontloader_rt1000.py`](build_fontloader_rt1000.py) and [`fontloader_rt1000_extradump_uart6.hex`](fontloader_rt1000_extradump_uart6.hex) record the loader used for the additional captures.
- [`restore_app_from_dump.hex`](restore_app_from_dump.hex) is **derived from the captured MCU application**. It is not a separate dump or a factory firmware image.

These are research captures, not firmware releases. Do not flash a raw dump or the derived HEX without verifying the target radio, memory layout and recovery method.
