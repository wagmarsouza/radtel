# RT-1000 Pro — TX Power 3 níveis (High = reg0x36 0xFFBF, todas as variantes)

Conjunto de **12 variantes** do firmware do **Radtel RT-1000 Pro** (fábrica **V1.23 / V1_23_261016**), todas com o mod **TXPWR_3LEVELS** na nova forma: o nível **High** passou a **forçar `reg0x36 = 0xFFBF`** (bias/VRAMP no máximo útil) e a **ignorar a calibração de potência da banda em todos os modos** (FM e AM). Os níveis **Low** e **Middle** ficam **inalterados** (seguem a calibração de fábrica).

Antes, o High gravava `0xFCFF` (o `set_pa_power` de fábrica fixa o byte baixo em `0xFF` e o bias ≤ `0xFC`); agora um pequeno trampolim desvia o caminho do High e escreve `0xFFBF` direto, pulando o `set_pa_power`.

> ⚠️ **Potência máxima real.** Forçar `reg0x36 = 0xFFBF` leva a PA ao teto do bias/VRAMP, acima do que a calibração de fábrica aplicaria. Pode exceder a potência nominal da banda e esquentar mais o PA. Use por sua conta e risco, dentro da sua licença/faixa.

## O trampolim e a ressalva do bloco de defaults

Estas variantes têm **244.700 bytes** (layout de fábrica, sem a *cave* livre que só existe no build de 11 modos). O trampolim de 14 bytes é alojado na **cauda do bloco de padrões de fábrica 0xFF** (DTMF / APRS): `0x0802B8AE` nas variantes comuns, `0x0802BD3E` nas variantes **MODES9**.

- Nenhum literal do firmware referencia esses 14 bytes; o único risco é um **factory-reset** reescrever defaults de DTMF/APRS a partir dali. Na prática isso não afeta o TX; se mexer em DTMF/APRS de fábrica, regrave.
- A imagem **não pode crescer** (chip de 256 KB já cheio), por isso não há alternativa sem reaproveitar esse bloco.

## Validação (honesta)

- **Diferencial Unicorn + Renode:** em cada variante o caminho do High escreve `reg0x36 = 0xFFBF` nos dois modos (FM e AM), e **Low/Middle seguem inalterados**. Round-trip `.hex ⇄ .bin` idêntico.
- No **1000, o FM usa só o `reg0x36`**; o AM usa `reg0x36` + a portadora pelo DAC do MCU (`0x4000741C`). Como a portadora do DAC é constante entre níveis, **o AM pode não dar 3 potências bem distintas** — os 3 níveis mudam o `reg0x36`, não a portadora. (Escalar a portadora AM é uma 2ª edição possível, ainda não feita.)
- **NÃO testado em rádio.** Falta bancada do operador.

## Como gravar

Use o gravador/CPS do RT-1000 Pro. O `.bin` é o layout de fábrica (244.700 B, base `0x08002800`, bootloader `0x08000000–0x080027FF` preservado); o `.hex` está no formato do gravador (Intel HEX, start `0x080029E1`). **Confira o SHA-256 antes de gravar.** Para reverter, regrave o firmware de fábrica `V1_23_261016`.

## As 12 variantes

Todas trazem **TXPWR_3LEVELS (High = 0xFFBF)**. Os demais nomes indicam os recursos combinados:
`AIRTOG` = alterna TX na faixa aérea · `TXPTT` = PTT de TX · `RXWIN` = janela de RX · `VFO8` = 8 VFOs · `DSBAM50` = DSB-AM · `CROSSBAND` = crossband repeat · `NOCLICK` = sem clique de tecla · `ALLMODES` = 6 modos extras (WFM/NFM/BYP/RAW/CW/FSK) · `MODES9` = 9 modos no menu.

## SHA-256

| Arquivo | Bytes | SHA-256 |
|---|---|---|
| `V1_23_261016_AIRTOG_TXPTT_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS.bin` | 244700 | `5bec95ab149a7a56c0addda014983de5d96e5dcc6f72afb5a2b2a069ce927fd2` |
| `V1_23_261016_AIRTOG_TXPTT_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS_ALLMODES.bin` | 244700 | `015c25bea9ffebf56ef881fe2d506bbdfed8adc92e0aa6db0786bb00c26ca4da` |
| `V1_23_261016_AIRTOG_TXPTT_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS_CROSSBAND.bin` | 244700 | `0aae7f87555e821bb46d6a3a9fcc8d58d6032fc998345754ab1e09a65033eb13` |
| `V1_23_261016_AIRTOG_TXPTT_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS_CROSSBAND_NOCLICK.bin` | 244700 | `b4d408d6eb327d4ea7b603c20421a5132347846182d54d596f59a4fb992ebdb4` |
| `V1_23_261016_AIRTOG_TXPTT_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS_CROSSBAND_NOCLICK_ALLMODES.bin` | 244700 | `3b57eb89bdfef5d1d403db5857608ce27078093918eafc33c0c4365d698d97a6` |
| `V1_23_261016_AIRTOG_TXPTT_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS_CROSSBAND_NOCLICK_MODES9.bin` | 244700 | `8a7cb9acf9113fbedefcb850bf036febe55868a27bc514f5aed52154f7a593e9` |
| `V1_23_261016_AIRTOG_TXPTT_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS_MODES9.bin` | 244700 | `281db07cffa2688695ed377f2e0e9def85d102d0c02d62b718ab298adf2c0994` |
| `V1_23_261016_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS_CROSSBAND.bin` | 244700 | `7df9fb84e17d41ca80dd036fa33a7e02603c363c82ef7f9164d37551d8346e96` |
| `V1_23_261016_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS_CROSSBAND_NOCLICK.bin` | 244700 | `e497d5ec82e6d89e57e0952de4995b4d667206586121c0d14fc0bf6f4bead2af` |
| `V1_23_261016_TXPTT_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS_CROSSBAND.bin` | 244700 | `5ea768d92b7ac82687ba0345311bb5ce868fa495338cefb10ef36a4733102e0b` |
| `V1_23_261016_TXPTT_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS_CROSSBAND_NOCLICK.bin` | 244700 | `54d1984b07ab327db604f4e14437f48a615c6dca07a3a0733ba9c6aa649f0c0f` |
| `V1_23_261016_TXPWR_3LEVELS.bin` | 244700 | `f028821656b9e7cd840760bfa7896e970ef94d0df67ca68c9e58b31e1872d8bf` |
| `V1_23_261016_AIRTOG_TXPTT_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS.hex` | 673024 | `34651a44c1532b603d491c5df1bb1a1d60f570d16462e305d931b1d9b805e288` |
| `V1_23_261016_AIRTOG_TXPTT_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS_ALLMODES.hex` | 673024 | `0c50d3edaae767028812a6ef830ed8a7d1cae6198bbb4ed9cb7f375f1524dc06` |
| `V1_23_261016_AIRTOG_TXPTT_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS_CROSSBAND.hex` | 673024 | `87d1e7d7449f3e97f518298a8e449c91f0984caea08bf4c50af589185c7f9494` |
| `V1_23_261016_AIRTOG_TXPTT_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS_CROSSBAND_NOCLICK.hex` | 673024 | `ff8d4a8d6e4897a342ed0bf3d1974fe48e3c0134bd34f6327f8121e329113500` |
| `V1_23_261016_AIRTOG_TXPTT_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS_CROSSBAND_NOCLICK_ALLMODES.hex` | 673024 | `3812a3764f6d55577663e163ff676c41d67caa9dcd8841764841c637d1efbae9` |
| `V1_23_261016_AIRTOG_TXPTT_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS_CROSSBAND_NOCLICK_MODES9.hex` | 673024 | `bc0cf41bd8c4223ad4e15664012cb7f8c37a7b9f3257182d82ba5dd24b08b55c` |
| `V1_23_261016_AIRTOG_TXPTT_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS_MODES9.hex` | 673024 | `523872edb82114c7f48ae09814f9c69c999b2472fe8b9ccf6971a98aa792ede6` |
| `V1_23_261016_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS_CROSSBAND.hex` | 673024 | `d496584cdbb76d4b54f8cb49726bd279e454d95873dbd4793e14c97ca789d551` |
| `V1_23_261016_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS_CROSSBAND_NOCLICK.hex` | 673024 | `1405670db1dff67a22aee1ae21c193c410b4980d1c50c6b876d9ab3218e9d54a` |
| `V1_23_261016_TXPTT_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS_CROSSBAND.hex` | 673024 | `9bb1b9bf40e81e351098d3aa10f282f351cb247b0517c4719d81713913d48a3a` |
| `V1_23_261016_TXPTT_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS_CROSSBAND_NOCLICK.hex` | 673024 | `580f6e7e899e9b9eff56f3b05eb41e7ee584b227d7d9cb29cb33d008be5bd02b` |
| `V1_23_261016_TXPWR_3LEVELS.hex` | 673024 | `0cce0491f9c152397690663cbfdc1bd0eb896fab9e37382b235f51f1693903af` |

## Isenção

Projeto de estudo / engenharia reversa para donos do próprio aparelho. Sem afiliação com a Radtel. Sem garantia. Transmitir fora da sua licença/faixa autorizada é ilegal na maioria dos países — e o nível **High** aqui empurra a PA ao máximo; o uso é responsabilidade de quem grava e transmite.
