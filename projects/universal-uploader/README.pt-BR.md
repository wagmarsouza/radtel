# Radtel RT-1000 / RT-1000 Pro Universal Firmware Uploader

Aplicativo WinForms portátil para Windows 11 que seleciona firmware Intel HEX externo, valida integralmente o arquivo, simula a atualização sem abrir porta serial e, somente após validação e confirmação, executa a sequência de comunicação comprovada no uploader original.

## Executável

- [Download da versão v1.3.0](https://github.com/wagmarsouza/radtel/releases/tag/uploader-v1.3.0).
- `Release/Radtel_RT-1000_Universal_Uploader_PT-BR.exe`
- `Release/Radtel_RT-1000_Universal_Uploader_EN.exe`

Não requer instalação, serviço, conexão com a internet, telemetria ou privilégio administrativo. Usa o .NET Framework presente no Windows 11.

## Uso rápido

1. Escolha explicitamente RT-1000 ou RT-1000 Pro.
2. Clique em **Procurar arquivo** e selecione um `.hex`.
3. Clique em **VALIDAR FIRMWARE**.
4. Execute **SIMULAÇÃO / DRY RUN** antes de qualquer operação real.
5. Para atualização real, selecione manualmente uma porta COM e confirme o diálogo de risco.

O programa nunca abre uma porta ao iniciar. O botão real permanece desabilitado sem firmware válido, dados contínuos dentro da região da aplicação e porta selecionada.

## Evidências principais

- Original: PE32 x86, .NET Framework 4 Client Profile, WinForms, não assinado.
- Firmware original armazenado em uma string Intel HEX `allcode`.
- Região entregue ao gravador original: `0x08002800–0x0803FFFF`, 251.904 bytes.
- Firmware externo de teste: V1.23, data interna 2026-10-16, 244.700 bytes contínuos.
- A página oficial da Radtel publica V1.23 conjuntamente para RT-1000/RT-1000PRO: <https://www.radtels.com/pages/software-download>.
- O HEX externo difere do embutido em dois bytes de dados e não contém o registro opcional tipo 05.

## Segurança

- Checksums Intel HEX, EOF, tipos 00–05, sobreposição, duplicatas, lacunas e regiões são verificados.
- Dados abaixo de `0x08002800` ou acima de `0x0803FFFF` são bloqueados.
- O tamanho dos dados pode superar os 244.700 bytes do V1.23 até o máximo de 251.904 bytes enviados pelo gravador. A imagem deve ser contínua desde `0x08002800`; bytes restantes seguem preenchidos com zero.
- Não existe opção de ignorar proteções.
- O modo real aborta em timeout/resposta inesperada; não retransmite automaticamente porque isso não foi comprovado seguro no protocolo original.

## Estado da validação

Os testes automatizados incluem os limites de tamanho e endereço. Nenhuma gravação física foi realizada para validar esta alteração.

As versões PT-BR e EN podem ser compiladas juntas com:

```powershell
& .\projects\universal-uploader\Build-All.ps1
```

Os testes de cada idioma podem ser executados com:

```powershell
& .\projects\universal-uploader\Run-All-Tests.ps1
```

Consulte `Analysis/ReverseEngineeringReport.md`, `Analysis/Protocol.md`, `Documentation/UserManual.md` e `Documentation/KnownLimitations.md` para detalhes.
