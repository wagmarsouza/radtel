# Extrator de firmware de pacotes Radtel RT-1000 / RT-1000 Pro

Aplicativo portátil para Windows 11 que realiza análise estática e offline de executáveis de atualização, recuperando candidatos Intel HEX incorporados sem executar o pacote de entrada.

[English](README.md)

## Recursos

- Inspeção estática de PE: arquitetura, CLR, seções, hashes, overlay e presença de tabela de certificados.
- Busca por sequências Intel HEX completas em ASCII e UTF-16LE.
- Lista de múltiplos candidatos com offset, região, codificação, SHA-256, registros, intervalo de memória e validação.
- Registros Intel HEX 00–05, com verificação de checksum, EOF, sobreposição, duplicação, lacunas, comprimento e endereços.
- Extração lógica fiel, relatório de procedência e manifesto JSON.
- Comparação do mapa de memória com um HEX externo.
- Conversão simples de Intel HEX para BIN, explicando o preenchimento de lacunas.
- Conversão simples de BIN para Intel HEX, com perfil recomendado para RT-1000, opção avançada de endereço e validação automática.
- Compilações em português do Brasil e inglês, com troca de idioma também disponível na interface.
- Sem porta COM, gravação, telemetria, internet ou execução do pacote analisado.

## Limite de segurança

O EXE selecionado é aberto somente para leitura estática. O programa não utiliza `Assembly.Load`, `LoadLibrary` ou `Process.Start` no pacote ou no conteúdo incorporado. O tamanho máximo de entrada é 256 MiB e todos os offsets PE são verificados.

## Resultado da validação privada

O pacote privado conhecido foi identificado como x86 PE32 com CLR. Foi encontrado um candidato Intel HEX válido em UTF-16LE na seção `.text`, no offset `0x148BE`: 15.300 registros e 244.700 bytes de dados. O mapa de memória difere do HEX externo em exatamente dois endereços. Nem o pacote nem o firmware extraído serão publicados.

## Compilação

```powershell
& .\projects\firmware-package-extractor\Build.ps1
```

## Testes

```powershell
& .\projects\firmware-package-extractor\Tests\Run-Tests.ps1
```

Os testes públicos utilizam apenas pacotes sintéticos.

## Limitações

Firmwares criptografados, ofuscados ou comprimidos não são descriptografados nem têm suas proteções contornadas. Consulte [Limitações conhecidas](Documentation/KnownLimitations.md).

## Licença e marcas

O novo código-fonte utiliza a licença MIT do repositório. Radtel e os nomes dos produtos pertencem aos seus titulares. Este projeto é independente e não possui afiliação ou endosso da Radtel.
