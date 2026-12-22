# RT-1000 Pro — mapa corrigido da captura serial

Fonte do mapa do AT32F423: [manual de referencia da Artery](https://www.arterychip.com/download/RM/RM_AT32F423_EN_V2.03.pdf), secoes 1.3, 2.1 e 5.1. Comunicacao COM3 pelo loader `RT1KPRO1` a 115200. Os arquivos foram conferidos por tamanho e SHA-256 contra `manifest.json`.

| Arquivo | Regiao | Intervalo inclusivo | Tamanho |
|---|---|---|---:|
| `flash_interna_mcu.bin` | Flash principal do MCU; inclui bootloader do radio e aplicacao | `0x08000000..0x0803FFFF` | 262.144 B |
| `chip_spi_externo.bin` | Flash SPI externa; capacidade retornada pelo PING | offset `0x000000..0x3FFFFF` | 4.194.304 B |
| `ram.bin` | SRAM em uso no momento da captura | `0x20000000..0x2000BFFF` | 49.152 B |
| `boot_memory_artery.bin` | Memoria de boot interna do AT32 (area de informacao) | `0x1FFFA400..0x1FFFF3FF` | 20.480 B |
| `user_system_data.bin` | Dados de sistema do AT32 (inclui configuracao de protecao/boot) | `0x1FFFF800..0x1FFFF9FF` | 512 B |
| `device_flash_size.bin` | Assinatura de capacidade da flash | `0x1FFFF7E0..0x1FFFF7E1` | 2 B |
| `device_uid.bin` | Identificador unico do MCU | `0x1FFFF7E8..0x1FFFF7F3` | 12 B |
| `boot_memory_slice_1FFFC000.bin` | Trecho redundante da memoria de boot | `0x1FFFC000..0x1FFFC3FF` | 1.024 B |

## Correcao do dump original

### Divisao da flash principal de 256 KB

| Intervalo | Conteudo observado |
|---|---|
| `0x08000000..0x080027FF` | 10 KB reservados ao bootloader do radio; 5.334 bytes diferentes de `FF` no dump. |
| `0x08002800..0x0803EE0B` | Janela da aplicacao; ultimo byte diferente de `FF` em `0x0803EE0B`. Contem firmware e loader de dump. |
| `0x0803EE0C..0x0803FFFF` | 4.596 bytes finais `FF` (apagados) dentro da flash fisica. |
| `0x08040000` em diante | Fora da flash principal de 256 KB deste MCU. |

Ha tambem a memoria de boot **separada** em `0x1FFFA400..0x1FFFF3FF`, capturada no arquivo proprio. Ela nao e continuacao linear da flash principal.

O arquivo antes chamado `option_bytes.bin` nao continha os dados de sistema: o endereco `0x1FFFC000` esta dentro da memoria de boot. Seu conteudo foi comparado byte a byte com o mesmo intervalo de `boot_memory_artery.bin` e e identico. Foi renomeado para `boot_memory_slice_1FFFC000.bin`, sem perda de dados. Os dados de sistema reais estao em `user_system_data.bin`, no endereco `0x1FFFF800`.

A assinatura `device_flash_size.bin` indica **256 KB** (`00 01`, little-endian). A flash SPI retornou **4 MB** no PING. O `manifest.json` foi corrigido para listar as oito capturas iniciais e as quatro capturas adicionais, com enderecos, tamanhos e SHA-256 verificados.

## Cobertura e limites do loader atual

Estao capturadas todas as regioes de memoria de armazenamento diretamente mapeadas no AT32F423, a SRAM completa e a flash SPI externa inteira. As faixas reservadas do mapa nao representam memoria adicional. O alias em `0x00000000` remapeia memoria ja capturada e nao acrescenta bytes unicos.

O dump da aplicacao na flash principal difere em **76 bytes** do arquivo local `fontloader_rt1000_uart6.bin`, todos concentrados na cave do loader (`0x0803EDB2..0x0803EE17`); o resto da janela de aplicacao coincide. Isto indica uma variante do loader no radio e nao falha de CRC do dump.

## Flash SPI externa — blocos reconhecidos no arquivo de 4 MB

Os nomes de algumas areas seguem o mapa de engenharia reversa do projeto; a ocupacao foi medida diretamente neste dump. Offset sempre relativo ao inicio de `chip_spi_externo.bin`. Uma area marcada como ocupada ainda pode conter espaco `FF` entre registros.

| Offset | Conteudo / evidencia | Ocupacao medida |
|---|---|---:|
| `0x000000..0x000FFF` | Calibracao; inicia com `9A` | 75,0% nao-FF |
| `0x001000..0x001FFF` | Copia da calibracao; **identica** ao bloco anterior | 75,0% nao-FF |
| `0x002000..0x002FFF` | Configuracao principal | 15,0% nao-FF |
| `0x003000..0x003FFF` | Copia da configuracao; difere da principal em **9 bytes** | 15,0% nao-FF |
| `0x004000..0x00FFFF` | Area de canais | 41,4% nao-FF |
| `0x01C100..0x01C2FF` | VFOs e estado adjacente (janela de inspecao) | 54,1% nao-FF |
| `0x01E000..0x03DFFF` | Area de zonas, conforme mapa do projeto | 3,4% nao-FF |
| `0x0F0000..0x0F1FFF` | Perfis | 1,1% nao-FF |
| `0x0F2000..0x0F3FFF` | Trilha GPS proposta no mapa; quase vazia | 2 bytes nao-FF |
| `0x0FE000..0x0FEBFF` | Configuracoes BT, GPS e APRS (3 blocos de 1 KB) | 12 / 329 / 96 bytes nao-FF |
| `0x100000..0x10FFFF` | Area de logo/recurso grafico; inicia `A5 34` | 16,1% nao-FF |
| `0x12E000..0x12FFFF` | Area rotulada log APRS no projeto | 99,9% nao-FF |
| `0x19C000..0x19FFFF` | Duas areas de fontes | 95,3% / 96,9% nao-FF |
| `0x352000..0x361FFF` | Area de voz/audio | ~100% nao-FF |
| `0x3FF000..0x3FF3FF` | Flag ALL BAND; comeca com ASCII `OFF` | 3 bytes nao-FF |
| `0x3FF400..0x3FF7FF` | Bloco de identificacao; comeca `CD AB 22 11` (`0x1122ABCD` LE) | 8 bytes nao-FF |

Outros offsets do arquivo de 4 MB foram igualmente capturados, mas nao estao inteiramente classificados por funcao. A presenca de bytes diferentes de `FF` confirma conteudo; a funcao de cada recurso exige decodificacao adicional.

## Captura adicional dos perifericos

O operador gravou `fontloader_rt1000_extradump_uart6.hex` e o script `dump_perifericos_rt1000.py` capturou pela COM3:

| Arquivo | Conteudo | Resultado de sanidade |
|---|---|---|
| `spi_jedec_id.bin` | ID JEDEC da flash SPI | `c8 40 16`; capacidade `0x16` corresponde a 4 MB |
| `rtc_bpr.bin` / `.csv` | 20 registradores BPR do RTC, 32 bits | 20 valores zero no momento da captura |
| `mcu_peripheral_regs.bin` / `.csv` | 58 registradores selecionados de GPIO, USART, SPI e CRM | 36 valores diferentes de zero |
| `bk4819_regs.bin` / `.csv` | 128 registradores do BK4819, 16 bits | reg `0x00=0x4819`; 104 valores diferentes de `0` e `0xFFFF` |

Todos os `.bin` adicionais foram validados por tamanho e SHA-256 e incluidos no `manifest.json`. Os `.csv` sao representacoes legiveis dos mesmos dados. Os registradores foram lidos em sequencia, portanto a captura nao e atomica.

`restore_app_from_dump.hex` foi gerado da aplicacao contida em `flash_interna_mcu.bin`; permite restaurar exatamente a imagem que estava no radio na primeira captura. Os scripts e o HEX usado na captura adicional tambem estao nesta pasta.

**Limite:** o firmware interno do Si4732 e do modulo GPS ATGM336H nao e exposto por esses comandos. O estado que estava na SRAM faz parte de `ram.bin`, mas nao equivale ao firmware interno desses chips. Os registradores de perifericos incluidos aqui foram selecionados para leitura sem acessar enderecos reservados ou registradores de dados de UART/SPI.
