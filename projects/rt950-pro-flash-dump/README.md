# RT-950 Pro — Dump do flash por setor (sem o firmware)

Dump do próprio aparelho (Radtel RT-950 Pro), 2026-12-21, separado em um `.bin` por setor.
**O setor de firmware/aplicação (`0x08003000..0x080641EC`) foi EXCLUÍDO** deste pacote.

Fontes: flash interna do MCU (`0x08000000`, 1 MB) e chip SPI externo (2 MB).

## Setores

### Flash interna do MCU
| arquivo | endereço | tamanho | conteúdo |
|---|---|---|---|
| `bootloader.bin` | 0x08000000 | 12 KB | bootloader OEM (código) |
| `dados_pos_app_08064800.bin` | 0x08064800 | 4 KB | dados após a aplicação (padrão de badge/ícone; incerto) |
| `codigo_secundario_08068000.bin` | 0x08068000 | 4 KB | código ARM secundário |
| `fontes_internas.bin` | 0x08069000 | 252 KB | fontes/bitmaps internos |

### Chip SPI externo (W25Q16)
| arquivo | offset | tamanho | conteúdo |
|---|---|---|---|
| `canais.bin` | 0x000000 | 20 KB | canais (ex.: 777-1..777-7) |
| `zonas.bin` | 0x008000 | 20 KB | zonas (ZoneOne..ZoneTen) |
| `aprs_config.bin` | 0x00E000 | 4 KB | config APRS (NOCALL/WIDE1/WIDE2) |
| `calibracao_apc.bin` | 0x00F000 | 8 KB | **calibração de APC/potência** (tabelas L/M/H por banda/frequência) |
| `aprs_beacons_status.bin` | 0x012000 | 8 KB | beacons/status APRS |
| `config_080000.bin` | 0x080000 | 4 KB | config pequena |
| `dados_08F000.bin` | 0x08F000 | 156 KB | dados/bitmaps (incerto) |
| `fontes_spi.bin` | 0x0E0000 | 980 KB | fontes/bitmaps SPI |

Os SHA-256 de cada arquivo estão em `MANIFEST.json`.

## Nota sobre a calibração de potência (L/M/H)
`calibracao_apc.bin` contém as tabelas de APC lidas no key-up pela rotina `0x0801FCB0`:
a potência real de L/M/H é definida pelo **DAC/APC** (invertido: valor menor = mais potência),
com tabela separada por nível e por frequência — **não** pelo `reg0x36` (que é {0x7F,0x57,0x57},
com M=H iguais).
