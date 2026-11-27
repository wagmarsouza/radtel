# Instruções de compilação

## Requisitos

- Windows 11.
- Visual Studio 2022 Community com Roslyn, ou `csc.exe` do .NET Framework.
- .NET Framework 4.x instalado.

## Compilar

No PowerShell, a partir da raiz do projeto:

```powershell
& .\projects\universal-uploader\Build-All.ps1
```

Saída:

- `projects\universal-uploader\Release\Radtel_RT-1000_Universal_Uploader_PT-BR.exe`
- `projects\universal-uploader\Release\Radtel_RT-1000_Universal_Uploader_EN.exe`

O script compila x86, otimizado, como WinExe e referencia somente assemblies do .NET Framework (`System`, `System.Core`, `System.Drawing`, `System.Management`, `System.Windows.Forms`).

## Executar testes

```powershell
& .\projects\universal-uploader\Run-All-Tests.ps1
```

Os relatórios são gravados em `Tests-PT-BR\test-results.txt` e `Tests-English\test-results.txt`. Os testes não abrem porta serial.

## Reproduzir a análise

As ferramentas e evidências privadas de engenharia reversa permanecem fora do repositório público. Os resultados comprovados estão resumidos na documentação versionada.
