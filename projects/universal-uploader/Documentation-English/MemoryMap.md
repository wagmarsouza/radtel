# Verified memory map

| Region | Size | Handling |
|---|---:|---|
| `0x08000000–0x080027FF` | 10,240 bytes | Never included by the original uploader; blocked. |
| `0x08002800–0x0803E3DB` | 244,700 bytes | Contiguous V1.23 firmware data footprint. |
| `0x0803E3DC–0x0803FFFF` | 7,204 bytes | Zero-filled by the original uploader. |
| `0x08002800–0x0803FFFF` | 251,904 bytes | Complete image sent in 246 blocks. |

The initial stack pointer and reset vector are validated as plausible Cortex-M values. The owner transcribed the marking visible in a close-up photograph of the RT-1000 Pro PCB as **Artery AT32F423RCT7-7**. The [manufacturer's datasheet](https://www.arterytek.com/download/DS/DS_AT32F423_V2.02_EN.pdf) lists this exact part with **256 KB of internal Flash**, spanning `0x08000000–0x0803FFFF`. PCB revisions, calibration layout, and configuration partitions have not been established.

The uploader accepts contiguous Intel HEX application data starting at `0x08002800` and ending anywhere up to `0x0803FFFF`. The remaining bytes are zero-filled in the fixed 251,904-byte serial image. This is the end of the MCU's specified internal Flash. No internal space exists above `0x0803FFFF` for a larger application on this part.
