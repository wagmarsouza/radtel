# RT-1000 Pro — Firmware mods (MODES9)

Build de firmware para o **Radtel RT-1000 Pro** (fábrica **V1.23 / V1_23_261016**) que adiciona **6 modos de modulação** ao menu, além de FM/AM/SSB — **9 no total**. Feito por engenharia reversa estática. Entregue em `.bin` (244.700 bytes, layout de fábrica) e `.hex` (formato do gravador).

> **Sem airband.** Este build **não** habilita TX na faixa aérea (108–137 MHz) — comportamento de fábrica mantido.

## Arquivos

| Arquivo | Tamanho | SHA-256 |
|---|---|---|
| `V1_23_261016_MODES9.bin` | 244.700 B | `bf0d54a6c224501cfd13851280ac7f6cfcddadb9f42799bd08e812fe7f6d94a8` |
| `V1_23_261016_MODES9.hex` | 673.024 B | `7a9283d91139bacbe3333b823d547d09110e3a694880c52994df1fea256fff43` |

## O que cada modo faz

| Modo | Base | RX | TX |
|---|---|---|---|
| FM / AM / SSB | o próprio | como de fábrica | como de fábrica |
| **WFM** | FM | áudio FM, filtro largo (25 kHz) | FM com o desvio **largo** da calibração da banda |
| **NFM** | FM | áudio FM, filtro estreito | FM com o desvio **estreito** |
| **BYP** | SSB | saída "bypass" do chip de RF | como o SSB da imagem |
| **RAW** | SSB | saída de banda base do chip | como o SSB da imagem |
| **CW** | SSB | como SSB, filtro estreito | **portadora sem modulação** (microfone desligado), chaveada pelo PTT |
| **FSK** | FM | saída FSK do chip ao áudio | **AFSK-sobre-FM** (os tons vêm de um dispositivo externo) |

- O modo escolhido aparece na tela do VFO (rótulo de 3 letras), além de FM/AM/SSB.
- **WFM aqui é FM-largo pelo BK4819**, não radiodifusão WFM (essa usa o chip BK1080, separado).
- **BYP/RAW/FSK são saídas cruas do chip de RF**; o que se ouve em cada uma depende de um receptor/decodificador acoplado.

## Validação (honesta)

- **Emulação diferencial Unicorn + Renode:** cada modo produz exatamente a sequência de escritas de registrador (reg0x47 demod, reg0x43 largura, reg0x40 desvio, reg0x30 mic) do modo-base equivalente mais a diferença intencional, e nenhuma outra. Re-validado de forma independente (Unicorn 16/16 + Renode 12/12 nos veneers).
- **NÃO testado em rádio.** A transmissão só pôde ser **emulada em 145 MHz** (fora dessa sub-banda a rotina lê a calibração na memória externa).
- Como cada saída crua (BYP/RAW/FSK) soa de fato é verificação de bancada.

## Não quebra canais

O modo-base (FM/AM/SSB) continua no campo original; o modo estendido fica num nibble livre. Combinação inválida ou perdida **reverte ao modo-base** — nunca corrompe o canal nem muda a frequência. Canais salvos guardam o modo no próprio rádio; se um canal for **editado pelo CPS de fábrica**, o modo estendido volta ao modo-base (basta re-selecionar no rádio).

## Como gravar

Use o gravador/CPS do RT-1000 Pro. O `.bin` é o layout de fábrica (244.700 bytes, base `0x08002800`, preserva o bootloader `0x08000000–0x080027FF`); o `.hex` está no formato do gravador (Intel HEX, start `0x080029E1`). **Confira o SHA-256 antes de gravar.**

## Reverter

Regrave o firmware de fábrica original (`V1_23_261016`) — nada aqui é permanente.

## Isenção

Projeto de estudo / engenharia reversa para donos do próprio aparelho. Sem afiliação com a Radtel. Sem garantia. Transmitir fora da sua licença/faixa autorizada é ilegal na maioria dos países — o uso é responsabilidade de quem grava e transmite.
