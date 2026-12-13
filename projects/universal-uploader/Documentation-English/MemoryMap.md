# Verified memory map

| Region | Size | Handling |
|---|---:|---|
| `0x08000000–0x080027FF` | 10,240 bytes | Never included by the original uploader; blocked. |
| `0x08002800–0x0803E3DB` | 244,700 bytes | Contiguous V1.23 firmware data footprint. |
| `0x0803E3DC–0x0803FFFF` | 7,204 bytes | Zero-filled by the original uploader. |
| `0x08002800–0x0803FFFF` | 251,904 bytes | Complete image sent in 246 blocks. |

The initial stack pointer and reset vector are validated as plausible Cortex-M values. A close-up photograph of the RT-1000 Pro PCB identifies the MCU marking as **Artery AT32F435CGT7**. The [manufacturer's datasheet](https://www.arterychip.com/download/DS/DS_AT32F435_437_V2.12_EN.pdf) lists this exact part with **1,024 KB of internal Flash**, physically spanning `0x08000000–0x080FFFFF`. PCB revisions, calibration layout, and configuration partitions have not been established.

The uploader accepts contiguous Intel HEX application data starting at `0x08002800` and ending anywhere up to `0x0803FFFF`. The remaining bytes are zero-filled in the fixed 251,904-byte serial image. The MCU has additional physical Flash above `0x08040000`, but support for writing it through the radio's bootloader remains unverified. The uploader therefore does not send data above `0x0803FFFF`.
