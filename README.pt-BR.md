# Ferramentas comunitárias para Radtel RT-1000 / RT-1000 Pro / RT-950 Pro

Ferramentas independentes e offline para Windows destinadas à inspeção e ao trabalho com firmwares do Radtel RT-1000 / RT-1000 Pro, além de firmwares modificados pela comunidade para o RT-1000 Pro e o RT-950 Pro.

[English](README.md)

## Ferramentas Windows (RT-1000 / RT-1000 Pro)

Estes dois aplicativos de desktop são **somente para o RT-1000 / RT-1000 Pro**. Para o conteúdo do RT-950 Pro, veja a seção de firmwares modificados mais abaixo.

### [Universal Firmware Uploader](projects/universal-uploader/README.pt-BR.md)

Valida firmwares Intel HEX externos, oferece simulação sem hardware e preserva a sequência de atualização recuperada do atualizador .NET original. A versão do projeto gera executáveis em português do Brasil e inglês.

### [Firmware Package Extractor](projects/firmware-package-extractor/README.pt-BR.md)

Analisa estaticamente pacotes executáveis sem executá-los, extrai candidatos Intel HEX coerentes, compara mapas de memória e converte Intel HEX ↔ BIN. Inclui executáveis em português do Brasil e inglês.

## Firmwares modificados (RT-1000 Pro)

Firmwares modificados para o RT-1000 Pro estão publicados como `.bin` / `.hex` para download em [Releases](https://github.com/wagmarsouza/radtel/releases) - veja [**RT-1000 Pro firmware mods**](https://github.com/wagmarsouza/radtel/releases/tag/firmware-mods-v1): RX/sintonia 18-999 MHz, TX em DSB/AM, potência em 3 níveis, RX cross-band e opções de tela. Grave com o Universal Uploader acima; cada arquivo traz seu SHA-256.

## Firmwares modificados (RT-950 Pro)

Firmwares modificados pela comunidade para o **RT-950 Pro** (fábrica V0.30) são entregues como dois patches — veja [`projects/rt950-pro-firmware-mods/`](projects/rt950-pro-firmware-mods/README.pt-BR.md) e a versão [**RT-950 Pro firmware mods**](https://github.com/wagmarsouza/radtel/releases/tag/rt950-firmware-mods-v1): RX/TX amplo 18–999 MHz, airband (108–136 MHz) sem forçar AM, TX em SSB via DSB-AM de portadora reduzida, rótulos FM/AM/SSB no VFO e um toggle AIRTOG opcional (ligar + `0`) que habilita o TX na airband com um ícone de avião. A versão [**RT-950 Pro firmware mods v2**](https://github.com/wagmarsouza/radtel/releases/tag/rt950-firmware-mods-v2) acrescenta a correção do nível de TX em AM/SSB e os builds de 9 modos (FM AM SSB WFM NFM BYP RAW CW FSK), incluindo o build canônico de 9 modos testado em bancada `RT950_OEM_V0.30_v18_9MODOS_CANONICO`. Entregue em `.BTF` / `.bin`; cada arquivo traz seu SHA-256.

## Capturas dos aparelhos

- [Captura serial completa do RT-1000 Pro](projects/rt1000-pro-full-dump/README.pt-BR.md): flash principal do MCU, flash SPI externa, SRAM, memória de boot e campos de sistema do AT32, além de registros selecionados. Inclui mapa e manifesto SHA-256. A imagem do MCU contém o loader de dump instalado.
- [Setores da flash do RT-950 Pro](projects/rt950-pro-flash-dump/README.md): setores selecionados das flashes interna e externa, com manifesto próprio; aplicação e identificadores não incluídos.

## Política do repositório

- As capturas de aparelhos indicadas acima foram publicadas para pesquisa. Os respectivos README informam exatamente quais regiões e identificadores estão incluídos.
- Executáveis originais do atualizador do fabricante e arquivos de análise privados não relacionados ficam fora do repositório.
- Os executáveis dos aplicativos são gerados pelo GitHub Actions e anexados às versões, sem serem armazenados no código-fonte.
- As duas ferramentas funcionam offline e não possuem telemetria.

## Tags das versões

- Uploader: `uploader-vX.Y.Z`
- Extrator: `extractor-vX.Y.Z`
- Firmwares modificados (RT-1000 Pro): `firmware-mods-v1`
- Firmwares modificados (RT-950 Pro): `rt950-firmware-mods-v1`, `rt950-firmware-mods-v2`

## Aviso

Radtel e os nomes dos produtos pertencem aos seus respectivos titulares. Este projeto comunitário é independente e não possui afiliação ou endosso da Radtel. Extração ou validação não comprova que um firmware seja seguro ou compatível com determinado rádio.

## Licença

O código-fonte novo utiliza a [licença MIT](LICENSE). Firmwares e programas de terceiros não são abrangidos por essa licença.
