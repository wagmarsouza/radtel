# RT-950 Pro — Dump do flash por setor (sem o firmware)

Dump do próprio aparelho (Radtel RT-950 Pro), 2026-12-21, separado em um `.bin` por setor,
**alinhado ao mapa oficial da captura** (`MAPA_REGIOES_E_CHUNKS.md` do `dump_total_20261221_183017`).

**Firmware/aplicação EXCLUÍDO:** imagem BTF `0x08003000..0x080637FF` (comparada byte a byte com o `.bin` gerado: zero diferenças).

Fontes: flash interna do MCU (`0x08000000`, 1 MB) e chip SPI externo W25Q16 (2 MB).
Não incluídos (identificadores / ROM de sistema): `system_boot_rom`, `uid_96bit`, `user_system_data`, `flash_size_register`.

## Flash interna do MCU
| arquivo | endereço | tamanho | conteúdo |
|---|---|---|---|
| `bootloader.bin` | 0x08000000 | 12 KB | bootloader OEM (antes da aplicação) |
| `dados_fora_btf_08063800.bin` | 0x08063800 | 8 KB | bytes gravados fora da imagem BTF (origem não estabelecida) |
| `dados_fora_btf_08068000.bin` | 0x08068000 | 256 KB | bytes gravados fora da imagem BTF (origem não estabelecida) |

## Chip SPI externo
| arquivo | offset | tamanho | conteúdo |
|---|---|---|---|
| `canais.bin` | 0x000000 | 20 KB | canais (atribuição V0.27: 990 × 32 B em 0x0..0x7BBF) |
| `vfo_config.bin` | 0x008000 | 20 KB | VFO A/B/C + Configurações (atribuição V0.27); strings `ZoneOne..Ten` |
| `aprs.bin` | 0x00E000 | 4 KB | config APRS (NOCALL/WIDE1/WIDE2) *(empírico)* |
| `calibracao_fabrica.bin` | 0x00F000 | 4 KB | **calibração de fábrica** — APC/potência L/M/H por banda/frequência |
| `dados_010000.bin` | 0x010000 | 4 KB | dados após a calibração (origem não estabelecida) |
| `aprs_beacons.bin` | 0x012000 | 8 KB | beacons/status APRS *(empírico)* |
| `config_080000.bin` | 0x080000 | 4 KB | config pequena |
| `imagem_abertura.bin` | 0x08F000 | 156 KB | imagem de abertura RGB565 (splash 240×320 em 0x90000..0xB57FF) |
| `fontes_glifos.bin` | 0x0E0000 | 980 KB | bloco de fontes/glifos |

SHA-256 de cada arquivo em `MANIFEST.json`.

## Calibração de potência (L/M/H)
`calibracao_fabrica.bin` contém as tabelas de APC lidas no key-up por `0x0801FCB0`. A potência real de
L/M/H é definida pelo **DAC/APC** (invertido: valor menor = mais potência), com tabela separada por nível
e por frequência — **não** pelo `reg0x36` (que é {0x7F,0x57,0x57}, com M=H iguais).

## Nota de atribuição
As atribuições "VFO/Config/canais" vêm do código-fonte da V0.27; o mapa oficial ressalva que a distribuição
de bytes do dump confirma presença de dados, mas não valida sozinha todos os formatos da V0.30. Setores
marcados "origem não estabelecida" têm dados, porém função não confirmada.
