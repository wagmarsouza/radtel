# RT-1000 Pro — captura adicional dos perifericos

**Resultado de bancada:** operador gravou o HEX adicional; captura pela COM3 concluida. Os quatro `.bin` e tres `.csv` de perifericos estao nesta pasta. O ID JEDEC foi `c8 40 16`, o BK4819 respondeu `0x4819` no registrador 0, e o manifesto foi atualizado. Os passos abaixo documentam a reproducao.

## Estado

O loader anterior respondeu `RT1KPRO1` na COM3, mas respondeu status `0xFF` ao comando novo 10. A imagem adicional foi gravada pelo operador e a captura subsequente concluiu sem erro.

Imagem preparada: `fontloader_rt1000_extradump_uart6.hex` (Intel HEX completo da janela de aplicacao 0x08002800..0x0803FFFF). SHA-256 do **HEX**: `4e89ca337ee1ff1dcc2926a9e0c09df982aeb9d86df490f54c5cd18f01acc77c`.

O build confirmou round-trip HEX→binario; as diferencas contra `modes11_combo.bin` ficam apenas no gancho 0x08024426 e na area livre 0x0803EAC8..0x0803FFFF. O teste Unicorn processou os comandos normais e os extras 8, 9, 10 e 11, com CRC valido. Isso nao substitui validacao fisica.

## O que a imagem adicional permite ler

| Comando | Captura | Tamanho esperado |
|---|---|---:|
| 8 | 20 registradores BPR do RTC, lidos como palavras de 32 bits | 80 B |
| 9 | BK4819: registradores 0x00..0x7F, leitura 3-wire stock | 256 B |
| 10 | Identificacao JEDEC da flash SPI externa | 3 B |
| 11 | 58 registradores selecionados do MCU (GPIO, USART, SPI e CRM), leitura de 32 bits | 464 B no arquivo de pares endereco/valor |

O comando 11 tem uma whitelist de enderecos; nao acessa registradores de dados de UART/SPI nem enderecos reservados. O script `dump_perifericos_rt1000.py` grava os `.bin`, cria `.csv` legiveis e adiciona os hashes ao `manifest.json` do dump principal. A leitura do BK4819 e sequencial, logo nao representa um instante atomico.

## Passos de bancada (apos autorizacao do operador para gravar)

1. Pelo UniversalUploader, gravar `fontloader_rt1000_extradump_uart6.hex` e fechar o uploader.
2. Ligar o radio segurando a mesma tecla que ativou o dump anterior.
3. Na pasta deste pacote, executar:

   ```powershell
   py -I dump_perifericos_rt1000.py COM3 .
   ```

4. Conferir `spi_jedec_id.bin`, `rtc_bpr.bin`, `mcu_peripheral_regs.bin`, `bk4819_regs.bin` e os CSVs.
5. Para voltar exatamente a aplicacao presente no momento do dump, regravar `restore_app_from_dump.hex` que esta na pasta do dump (SHA-256 `41a429c0427d52d30d6a9e173f8f62bfc95a517ec4f9e56bea26cbcd30145351`). **Ela inclui o loader antigo.** Para voltar ao combo sem loader, usar `modes11_combo.hex` do projeto, se este era o firmware pretendido.

## Limites

Si4732 e GPS ATGM336H nao expõem seu firmware interno como memoria do MCU; este loader nao possui comandos que lhes peçam um dump interno. Seus buffers e estado que estavam na SRAM ja fazem parte de `ram.bin`, mas isso nao equivale a um dump do firmware desses chips. Ler a revisao do Si4732 ou frases NMEA em tempo real exigiria comandos separados e estado de alimentacao/configuracao apropriado. A flash SPI externa e o BK4819 sao os chips adicionais com caminhos de leitura comprovados neste firmware.
