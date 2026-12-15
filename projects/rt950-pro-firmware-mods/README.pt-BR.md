# RT-950 Pro — Firmwares modificados (airband + modos)

Build comunitário de firmware para o **Radtel RT-950 Pro** (fábrica **V0.30**), feito por engenharia reversa estática. Entregue como **dois patches** sobre a imagem de fábrica. Cada patch é uma imagem completa e gravável, em `.BTF` (container do gravador) e `.bin` (imagem crua, 398.336 bytes, base `0x08003000`).

**O Patch 1 somado à camada AIRTOG do Patch 2 formam o build canônico final.** Gravar o **Patch 2** entrega tudo (ele já contém o Patch 1 mais a camada AIRTOG de TX na airband); o **Patch 1** é o mesmo build com o TX na airband e o indicador AIRTOG removidos.

## Patches

| Patch | O que faz |
|---|---|
| **Patch 1 — BASE** (`PATCH1_BASE_RX18-999_TXexcetoAIR`) | RX aberto **18–999 MHz** em AM/FM/SSB (inclui RX na airband); TX aberto **18–999 MHz exceto a airband 108–136 MHz** (TX na airband bloqueado); rótulos de modo **FM / AM / SSB** corretos em cada VFO; TX em SSB via DSB-AM com portadora reduzida. **Sem AIRTOG, sem ícone do avião.** |
| **Patch 2 — AIRTOG** (`PATCH2_AIRTOG_airbandTX`) | Tudo do Patch 1 **mais** o toggle **AIRTOG**: **ligar + `0`** habilita o TX na airband (108–136 MHz) em todos os modos, mostra um **ícone de avião** na barra de status e um splash **AIR ON / OFF**, e o estado persiste entre reinícios. É a imagem **canônica final**. |

> **Para habilitar o TX na airband (Patch 2 / AIRTOG):** ligue o rádio segurando a tecla **`0`** (**ligar + `0`**) para alternar o AIRTOG. Com ele LIGADO, o TX na airband (108–136 MHz) fica habilitado em todos os modos, o ícone do avião aparece e um splash **AIR ON / OFF** é mostrado; o estado persiste entre reinícios. O Patch 1 não tem TX na airband nem o toggle.

### Detalhe das funções

- **RX/TX amplo 18–999 MHz.** Os limites de faixa de fábrica são abertos para RX/sintonia e TX. No Patch 1 a airband (108–136 MHz) é a única faixa com TX bloqueado; no Patch 2 ela só transmite com o AIRTOG LIGADO.
- **Airband não força mais AM.** Em 108–136 MHz o rádio seguia um caminho que forçava AM; ambos os patches fazem RX e TX seguirem a modulação real do canal (FM / AM / SSB).
- **Rótulos de modo no VFO.** A tela de fábrica só mostrava "AM"; agora FM e SSB aparecem acima da frequência em cada um dos 3 VFOs, pela modulação real do canal.
- **TX em SSB — DSB-AM com portadora reduzida (honesto).** O BK4829 não gera SSB verdadeiro. O TX em SSB aqui é modulação de amplitude com o bias da portadora pela metade (≈ −6 dBc de portadora residual). É **banda dupla com portadora residual**, inteligível num receptor SSB, mas não é um sinal SSB limpo. A portadora não pode ser suprimida totalmente sem um braço de fase, que este chip não faz de forma limpa.
- **Posição do ícone do avião (Patch 2).** O ícone fica no vão livre à **esquerda** da barra superior, entre o ícone de **GPS** e o de **Crossband-Repeat**, sem sobrepor nenhum ícone existente (GPS, Crossband-Repeat, RPT-Speaker, Bluetooth, economia de energia, bateria).

## Arquivos

| Arquivo | Tamanho | SHA-256 |
|---|---|---|
| `RT950_OEM_V0.30_PATCH1_BASE_RX18-999_TXexcetoAIR.BTF` | 399.360 B | `28f6f3a80da8f2e66dfdca3abb46844ed068612472107192e39be79e600be67a` |
| `RT950_OEM_V0.30_PATCH1_BASE_RX18-999_TXexcetoAIR.bin` | 398.336 B | `60eff84c2ee6b427c38b5708bf10f3284472dd4c3813af55108d0982f08eaf99` |
| `RT950_OEM_V0.30_PATCH2_AIRTOG_airbandTX.BTF` | 399.360 B | `be35566355e8ebdbca73fadd928f5177edf245158db0489df69bcbd4df669af8` |
| `RT950_OEM_V0.30_PATCH2_AIRTOG_airbandTX.bin` | 398.336 B | `91e9b66eb5a223b9ee54fb95ae61bcf3e03b8358605191ef8bb4829a3cd1d4db` |

Os mesmos arquivos `.BTF` estão anexados em [**RT-950 Pro firmware mods**](https://github.com/wagmarsouza/radtel/releases/tag/rt950-firmware-mods-v1) na seção Releases.

## Validação (honesta)

- **Anti-brick (emulação).** O caminho de boot de cada imagem é **byte-a-byte idêntico** à imagem-base conhecida-boa, verificado por emulação diferencial de boot. O mod fica inteiramente numa região livre de flash acima da imagem de fábrica; o caminho de boot/OEM não é tocado.
- **RF, áudio e tela são fatos de bancada.** RX/TX amplo, o TX em SSB de portadora reduzida, o comportamento da airband, os rótulos do VFO e o ícone do avião foram confirmados no rádio do dono. A emulação só prova anti-brick e lógica, nunca o sinal na antena.
- O Patch 1 e o Patch 2 diferem só na camada AIRTOG; a modulação de SSB e todas as demais funções são idênticas entre eles.

## Como gravar

Use o gravador do RT-950 Pro com o arquivo `.BTF`. **Confira o SHA-256 antes de gravar.** A gravação é responsabilidade de quem grava e transmite.

## Reverter

Regrave o firmware de fábrica original (**V0.30**). Nada aqui é permanente.

## Isenção

Projeto de estudo / engenharia reversa para donos do próprio aparelho. Sem afiliação com a Radtel. Sem garantia. Transmitir fora da sua licença / faixa autorizada é ilegal na maioria dos países — o uso é responsabilidade de quem grava e transmite.
