# Instruções de compilação

## Requisitos

- Windows 11.
- Visual Studio 2022 Community com Roslyn, ou `csc.exe` do .NET Framework.
- .NET Framework 4.x instalado.

## Compilar

No PowerShell, a partir da raiz do projeto:

```powershell
& .\Source\Build.ps1
```

Saída:

`Release\Radtel_RT-1000_Universal_Uploader.exe`

O script compila x86, otimizado, como WinExe e referencia somente assemblies do .NET Framework (`System`, `System.Core`, `System.Drawing`, `System.Management`, `System.Windows.Forms`).

## Executar testes

```powershell
& .\Tests\Run-Tests.ps1
```

O relatório é gravado em `Tests\test-results.txt`. Os testes usam apenas arquivos temporários dentro de `Tests` e não abrem porta serial.

## Reproduzir a análise

`Source\Tools\analyze_pe.py` usa `pefile` local para gerar a estrutura PE. `Source\Tools\extract_embedded_hex.py` extrai a string `allcode` da saída do ILSpy. As versões usadas estão em `Analysis\ReverseEngineeringReport.md`.
