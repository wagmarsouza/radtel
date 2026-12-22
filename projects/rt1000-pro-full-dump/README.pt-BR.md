# RT-1000 Pro — captura serial completa

[English](README.md) · [Mapa de memória e conteúdo medido](MAPA_DUMP_COMPLETO.md) · [Somas SHA-256](manifest.json)

Captura de um RT-1000 Pro feita em 21–22/12/2026 pelo loader de manutenção na COM3, a 115200 baud. Os 12 arquivos `.bin` são as **12 saídas capturadas**; `boot_memory_slice_1FFFC000.bin` repete um trecho de `boot_memory_artery.bin`. Os três `.csv` permitem ler os registros dos periféricos. O manifesto contém endereço, tamanho, comando e SHA-256 de cada captura.

| Arquivo | Endereço ou origem | Bytes | Conteúdo |
|---|---|---:|---|
| [`flash_interna_mcu.bin`](flash_interna_mcu.bin) | `0x08000000–0x0803FFFF` | 262.144 | Flash principal inteira do MCU: bootloader do rádio e aplicação **com o loader de dump instalado**. Não é uma imagem OEM intacta. |
| [`chip_spi_externo.bin`](chip_spi_externo.bin) | offset `0x000000–0x3FFFFF` | 4.194.304 | Flash SPI externa inteira: calibração, canais, configurações e recursos. |
| [`ram.bin`](ram.bin) | `0x20000000–0x2000BFFF` | 49.152 | Estado da SRAM do MCU no momento da captura. |
| [`boot_memory_artery.bin`](boot_memory_artery.bin) | `0x1FFFA400–0x1FFFF3FF` | 20.480 | Memória de boot separada do AT32. |
| [`user_system_data.bin`](user_system_data.bin) | `0x1FFFF800–0x1FFFF9FF` | 512 | Dados de usuário/sistema do AT32. |
| [`device_flash_size.bin`](device_flash_size.bin) | `0x1FFFF7E0` | 2 | Campo de tamanho da flash do MCU: 256 KB. |
| [`device_uid.bin`](device_uid.bin) | `0x1FFFF7E8` | 12 | Identificador único deste MCU. |
| [`boot_memory_slice_1FFFC000.bin`](boot_memory_slice_1FFFC000.bin) | `0x1FFFC000–0x1FFFC3FF` | 1.024 | Trecho redundante da memória de boot, mantido como capturado. |
| [`spi_jedec_id.bin`](spi_jedec_id.bin) | SPI JEDEC `0x9F` | 3 | Identificação da flash externa `c8 40 16`. |
| [`rtc_bpr.bin`](rtc_bpr.bin) | `0x40002850–0x4000289F` | 80 | 20 registros de backup do RTC, todos zerados nesta captura. |
| [`mcu_peripheral_regs.bin`](mcu_peripheral_regs.bin) | registradores selecionados | 464 | 58 pares endereço/valor dos periféricos do MCU; veja o [CSV](mcu_peripheral_regs.csv). |
| [`bk4819_regs.bin`](bk4819_regs.bin) | registros BK4819 `0x00–0x7F` | 256 | 128 registros de 16 bits; veja o [CSV](bk4819_regs.csv). |

A leitura ocorreu em vários comandos; o conjunto **não é uma captura simultânea**. A flash SPI contém configurações, canais e calibração deste aparelho, e o pacote inclui seu identificador único. Os firmwares internos do Si4732 e do módulo GPS ficam em chips separados e **não foram lidos** por esses comandos.

## Arquivos de apoio

- [`manifest.json`](manifest.json): origem, tamanhos e SHA-256. Os builds locais `modes11_combo`, que não são dumps, ficaram fora da publicação.
- [`MAPA_DUMP_COMPLETO.md`](MAPA_DUMP_COMPLETO.md): mapa da flash do MCU, da flash SPI e correções dos rótulos da primeira captura.
- [`ROTEIRO_DUMP_PERIFERICOS_RT1000.md`](ROTEIRO_DUMP_PERIFERICOS_RT1000.md): roteiro da leitura dos periféricos.
- [`dump_rt1000_serial.py`](dump_rt1000_serial.py) e [`dump_perifericos_rt1000.py`](dump_perifericos_rt1000.py): scripts de captura no PC. [`fontloader_rt1000_extradump.c`](fontloader_rt1000_extradump.c), [`build_fontloader_rt1000.py`](build_fontloader_rt1000.py) e [`fontloader_rt1000_extradump_uart6.hex`](fontloader_rt1000_extradump_uart6.hex) documentam o loader da leitura adicional.
- [`restore_app_from_dump.hex`](restore_app_from_dump.hex): arquivo **derivado da aplicação capturada**, não é outro dump nem firmware OEM de fábrica.

Estas capturas são material de pesquisa, não versões de firmware. Antes de gravar qualquer dado bruto ou o HEX derivado, é preciso conferir o rádio de destino, o mapa de memória e o procedimento de recuperação.
