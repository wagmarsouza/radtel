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
- **Posição do ícone do avião (Patch 2).** O ícone fica no vão livre à **direita do ícone de Bluetooth** na barra superior (antes do ícone de economia de energia), sem sobrepor nenhum ícone existente (GPS, Crossband-Repeat, RPT-Speaker, Bluetooth, economia de energia, bateria) nem a hora do GPS travado.

## Arquivos

| Arquivo | Tamanho | SHA-256 |
|---|---|---|
| `RT950_OEM_V0.30_PATCH1_BASE_RX18-999_TXexcetoAIR.BTF` | 399.360 B | `30ccb8e6cead0542d41abffc55c154904bcd0faddb32fd1d95a469a920006eaf` |
| `RT950_OEM_V0.30_PATCH1_BASE_RX18-999_TXexcetoAIR.bin` | 398.336 B | `ea586663730f21c9a3696865f199d532ad41f20bb38b0546b4e948de5320c76a` |
| `RT950_OEM_V0.30_PATCH2_AIRTOG_airbandTX.BTF` | 399.360 B | `b8b5a8ea470b492dfe1aca5085f9d6e69372d80ddee9468ab5acf1cfd102e869` |
| `RT950_OEM_V0.30_PATCH2_AIRTOG_airbandTX.bin` | 398.336 B | `df4b9ccec6b2ef48028e75c8e8be0b52ea852ad97a5e868363cd5347e9b59e9a` |
| `RT950_OEM_V0.30_v17_FINAL_CBA_SSBdiv2_CANONICO.BTF` (= Patch 2) | 399.360 B | `b8b5a8ea470b492dfe1aca5085f9d6e69372d80ddee9468ab5acf1cfd102e869` |
| `RT950_OEM_V0.30_v17_FINAL_CBA_SSBdiv2_CANONICO.bin` (= Patch 2) | 398.336 B | `df4b9ccec6b2ef48028e75c8e8be0b52ea852ad97a5e868363cd5347e9b59e9a` |

Os mesmos arquivos `.BTF` estão anexados em [**RT-950 Pro firmware mods**](https://github.com/wagmarsouza/radtel/releases/tag/rt950-firmware-mods-v1) na seção Releases.

## Release v2 — correção do TX em AM/SSB e builds de 9 modos

Os builds mais novos estão anexados na versão [**RT-950 Pro firmware mods v2**](https://github.com/wagmarsouza/radtel/releases/tag/rt950-firmware-mods-v2). Eles mantêm o comportamento de faixa descrito acima (RX 18–999 MHz; TX 18–999 MHz exceto a airband 108–136 MHz, salvo com o AIRTOG ligado). As imagens de 9 modos são maiores que os dois patches (`.bin` de 401.408 ou 402.432 bytes, mesma base `0x08003000`).

| Build | O que é |
|---|---|
| `RT950_OEM_V0.30_v17_FINAL_CBA_SSBdiv2_CANONICO_TXPWR_LMH_ALLEQ` | 3 modos (FM / AM / SSB) com a correção do nível de TX em AM/SSB. |
| `RT950_OEM_V0.30_v18_9MODOS_TXMODO_TXPWR_LMH_ALLEQ` | 9 modos (FM AM SSB WFM NFM BYP RAW CW FSK) com RX e TX por modo e a correção do nível de TX em AM/SSB. |
| `RT950_OEM_V0.30_v18_9MODOS_CANONICO` | **Build canônico de 9 modos**: a imagem canônica do Patch 2 mais a camada de 9 modos (nove entradas no menu RX Modulation e rótulos de modo no VFO). Testado em bancada no rádio do dono. É anterior à correção do nível de TX em AM/SSB e à reformulação de RX/TX por modo do build `TXMODO_TXPWR_LMH_ALLEQ`. Também está nesta pasta. |

| Arquivo | Tamanho | SHA-256 |
|---|---|---|
| `RT950_OEM_V0.30_v18_9MODOS_CANONICO.BTF` | 402.432 B | `22be9f8d978b22b1d1165184cf456fe03e9debffb12c360f222b45d3425940c9` |
| `RT950_OEM_V0.30_v18_9MODOS_CANONICO.bin` | 401.408 B | `000f5fece1e22b415936ce3137b80137618c84ed672d54c76a28765f80240d84` |

O SHA-256 de todos os arquivos do v2 está em `SHA256SUMS_v2.txt`, anexado à versão.

## Release v3 — TX em AM melhorado (canônico de 9 modos)

O canônico de **9 modos** atual é `RT950_OEM_V0.30_v18_9MODOS_AM_MELHORADO`, anexado à versão [**RT-950 Pro firmware mods v3**](https://github.com/wagmarsouza/radtel/releases/tag/rt950-firmware-mods-v3). Mantém o comportamento de banda e os nove modos (FM AM SSB WFM NFM BYP RAW CW FSK) dos builds anteriores de 9 modos, e troca o TX em AM raso por uma **AM de verdade, modulada e profunda**.

- **TX em AM profundo por laço de software.** O BK4829 não tem modulador de AM, então a AM de fábrica é fraca. Este build roda uma ISR de timer que lê o microfone e **chaveia o PA por PWM**, modulando a amplitude da portadora — AM de verdade. A portadora em repouso fica perto do teto prático do chaveamento (~84% de duty) para potência, a profundidade da modulação é ajustada para os picos de voz afundarem bem sem sobremodular, e o nível acompanha a voz de forma dinâmica (rastreador de pico lento), fazendo a AM **"respirar"** entre alto e baixo, mais perto da AM do RT-1000 Pro. Um pequeno reforço de excitação do PA (APC) também é aplicado.
- **SSB / DSB.** Como antes, o chip não faz SSB verdadeiro; o caminho de SSB (modo 2) usa o mesmo motor de amplitude com o bias da portadora pela metade (DSB-AM de portadora reduzida, ≈ −6 dBc). Inteligível num receptor SSB, não um sinal SSB limpo.
- **Banda / modos / ícone** herdados dos builds anteriores (RX 18–999 MHz; TX 18–999 MHz exceto a faixa aérea 108–136 MHz, salvo com AIRTOG; rótulos de modo por VFO; ícone de avião).
- **Limitação conhecida.** O **tom de roger no fim do TX só é audível num receptor em FM** (o tom nativo é FM). Um roger modulado em AM para receptores AM/SSB está em desenvolvimento e **não** está neste build.

| Arquivo | Tamanho | SHA-256 |
|---|---|---|
| `RT950_OEM_V0.30_v18_9MODOS_AM_MELHORADO.BTF` | 403.456 B | `77756f4b8dc3f631c0d02b92e9ae643b139073cd033e138234e818135d3b7b66` |
| `RT950_OEM_V0.30_v18_9MODOS_AM_MELHORADO.bin` | 402.432 B | `9c2ea78719da72072294d118935f864ff61cbfed12504f00536e0c8f5ed007fa` |

A profundidade/potência do TX em AM e o comportamento dos modos foram **testados em bancada no rádio do dono** (AM real e com nuance em AM, e DSB de portadora reduzida em SSB). O SHA-256 de todos os arquivos do v3 está em `SHA256SUMS_v3.txt`, anexado à versão.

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
