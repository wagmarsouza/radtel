# Verified memory map

| Region | Size | Handling |
|---|---:|---|
| `0x08000000–0x080027FF` | 10,240 bytes | Never included by the original uploader; blocked. |
| `0x08002800–0x0803E3DB` | 244,700 bytes | Contiguous V1.23 firmware data footprint. |
| `0x0803E3DC–0x0803FFFF` | 7,204 bytes | Zero-filled by the original uploader. |
| `0x08002800–0x0803FFFF` | 251,904 bytes | Complete image sent in 246 blocks. |

The initial stack pointer and reset vector are validated as plausible Cortex-M values. The exact MCU, PCB revisions, calibration layout, and configuration partitions were not established.
