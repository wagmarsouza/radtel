# RT-1000 Pro — Firmware mods

Builds de firmware para o **Radtel RT-1000 Pro** (fábrica **V1.23 / V1_23_261016**), por engenharia reversa estática. Dois builds nesta pasta:

1. **MODES9** — só os 9 modos de modulação, **sem airband**, layout de fábrica (244.700 B).
2. **MODES9_SSB_USBLSB** — o combo completo: **11 modos** (9 + USB + LSB real) mais um conjunto de recursos de TX/RX. **Este build habilita TX na faixa aérea** (ver aviso).

> ⚠️ **AVISO DE FAIXA AÉREA (airband).** O build combo (`..._AIRTOG_..._SSB_USBLSB`) **habilita a transmissão em 108–137 MHz** (faixa da aviação). Transmitir nessa faixa sem autorização é **ilegal e perigoso** (pode interferir em comunicações aeronáuticas). Use apenas se você tiver licença/autorização e equipamento adequado. O build **MODES9** (sem airband) mantém o bloqueio de fábrica.

---

## Build 1 — MODES9 (9 modos, sem airband)

| Arquivo | Tamanho | SHA-256 |
|---|---|---|
| `V1_23_261016_MODES9.bin` | 244.700 B | `bf0d54a6c224501cfd13851280ac7f6cfcddadb9f42799bd08e812fe7f6d94a8` |
| `V1_23_261016_MODES9.hex` | 673.024 B | `7a9283d91139bacbe3333b823d547d09110e3a694880c52994df1fea256fff43` |

Adiciona **6 modos** (WFM/NFM/BYP/RAW/CW/FSK) ao menu, além de FM/AM/SSB. Comportamento de fábrica mantido no resto; **sem airband**.

## Build 2 — MODES9_SSB_USBLSB (11 modos, combo, COM airband)

| Arquivo | Tamanho | SHA-256 |
|---|---|---|
| `V1_23_261016_AIRTOG_TXPTT_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS_MODES9_SSB_USBLSB.bin` | 251.904 B | `881071557451f4ae81223e7f97c2920001f080d6723b051491cbe9f60cac9c41` |
| `V1_23_261016_AIRTOG_TXPTT_RXWIN_VFO8_DSBAM50_TXPWR_3LEVELS_MODES9_SSB_USBLSB.hex` | 692.832 B | `d07648e6a5b86fb8bc5792f1e2bb51a1b2849c9aab3184a61cb32ca0b4f143ff` |

Recursos combinados (lidos no nome do arquivo):

| Sigla | O que faz |
|---|---|
| **MODES9 + SSB_USBLSB** | 11 modos no menu (abaixo) — inclui **USB e LSB de banda lateral única real** (motor polar por fase) |
| **AIRTOG** | libera **TX na faixa aérea 108–137 MHz** (ver aviso acima) |
| **TXPTT** | ignora a trava "Only RX" por canal na verificação de TX (não libera faixa nenhuma por si) |
| **RXWIN** | abre a faixa de RX/VFO para **18–999 MHz** |
| **VFO8** | 8 VFOs |
| **DSBAM50** | o modo "SSB/DSB" transmite em AM com a **portadora reduzida (~50%)** — duas bandas laterais, portadora atenuada; vale para todo AM |
| **TXPWR_3LEVELS** | ajuste **Low / Middle / High** de potência, válido em FM, AM e SSB |

### Os 11 modos

| # | Modo | Base | RX | TX |
|---|---|---|---|---|
| 0 | FM | — | de fábrica | de fábrica |
| 1 | AM | — | de fábrica | de fábrica |
| 2 | DSB | AM | de fábrica | AM com portadora reduzida (DSBAM50) |
| 3 | WFM | FM | áudio FM, filtro largo (25 kHz) | FM com desvio **largo** da calibração |
| 4 | NFM | FM | áudio FM, filtro estreito | FM com desvio **estreito** |
| 5 | BYP | SSB | saída "bypass" crua do chip de RF | como o SSB da imagem |
| 6 | RAW | SSB | saída de banda base crua | como o SSB da imagem |
| 7 | CW | SSB | como SSB, filtro estreito | **portadora chaveada pelo PTT**, sem modulação |
| 8 | FSK | FM | saída FSK do chip | AFSK-sobre-FM (tons de um dispositivo externo) |
| 9 | **USB** | — | banda lateral superior (offset de sintonia) | **SSB real** por fase (motor polar: reg0x71 freq + reg0x70 envoltória) |
| 10 | **LSB** | — | banda lateral inferior | **SSB real** por fase (banda espelhada) |

- O modo escolhido aparece na tela do VFO (rótulo de 3 letras).
- **WFM aqui é FM-largo pelo BK4819**, não radiodifusão (essa usa o BK1080, separado).
- **BYP/RAW/FSK são saídas cruas do chip**; o que se ouve depende de um receptor/decodificador acoplado.

## Validação (honesta)

- **Emulação Unicorn + Renode.** Os modos derivados de FM/AM/SSB foram validados por diferença contra o modo-base equivalente (reg0x47 demod, reg0x43 largura, reg0x40 desvio, reg0x30/mic), sem efeito colateral. O menu de 11 itens e o seletor foram validados nos dois emuladores.
- **USB/LSB (SSB real) ainda NÃO confirmado em bancada.** O motor polar por fase foi validado só em emulação; há **risco de "phasing pulsante"** (como observado em plataforma parecida), com fallback para DSBAM. O **offset de sintonia de RX (DELTA) é um valor provisório**, não calibrado — a sintonia fina de USB/LSB pode precisar de ajuste de bancada.
- **Nada testado em rádio real por este projeto.** A TX só pôde ser emulada em 145 MHz (fora dessa sub-banda a rotina lê a calibração na memória externa).

## Não quebra canais

O modo-base (FM/AM/SSB) continua no campo original; o modo estendido fica em bits livres. Combinação inválida ou perdida **reverte ao modo-base** — nunca corrompe o canal nem muda a frequência. Um canal **editado pelo CPS de fábrica** volta ao modo-base (basta re-selecionar no rádio).

## Como gravar

Use o gravador/CPS do RT-1000 Pro. O `.bin` é o layout aceito pelo gravador (base `0x08002800`, bootloader `0x08000000–0x080027FF` preservado); o `.hex` está em Intel HEX (start `0x080029E1`). O combo tem **251.904 B** (o máximo que o gravador aceita — 246 blocos de 1024 B); o MODES9 tem o tamanho de fábrica (244.700 B). **Confira o SHA-256 antes de gravar.**

## Reverter

Regrave o firmware de fábrica original (`V1_23_261016`) — nada aqui é permanente.

## Isenção

Projeto de estudo / engenharia reversa para donos do próprio aparelho. Sem afiliação com a Radtel. Sem garantia. Transmitir fora da sua licença/faixa autorizada — **em especial na faixa aérea** — é ilegal na maioria dos países e pode ser perigoso; o uso é responsabilidade exclusiva de quem grava e transmite.
