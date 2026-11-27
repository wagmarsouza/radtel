param(
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$sourceRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = Split-Path -Parent $sourceRoot
$outputDir = Join-Path $projectRoot 'Release'
$output = Join-Path $outputDir 'Radtel_RT-1000_Universal_Uploader_PT-BR.exe'
$roslynCsc = 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'

if (-not (Test-Path -LiteralPath $roslynCsc)) {
    $roslynCsc = Join-Path $framework 'csc.exe'
}
if (-not (Test-Path -LiteralPath $roslynCsc)) {
    throw 'Compilador C# não encontrado.'
}

New-Item -ItemType Directory -Force -Path $outputDir | Out-Null
$sources = Get-ChildItem -LiteralPath $sourceRoot -Filter '*.cs' -File | Select-Object -ExpandProperty FullName
$references = @(
    (Join-Path $framework 'System.dll'),
    (Join-Path $framework 'System.Core.dll'),
    (Join-Path $framework 'System.Drawing.dll'),
    (Join-Path $framework 'System.Management.dll'),
    (Join-Path $framework 'System.Windows.Forms.dll')
)

$arguments = @(
    '/nologo', '/target:winexe', '/platform:x86', '/optimize+',
    '/langversion:5', "/out:$output"
)
foreach ($reference in $references) { $arguments += "/reference:$reference" }
$arguments += $sources

& $roslynCsc @arguments
if ($LASTEXITCODE -ne 0) { throw "Falha de compilação: $LASTEXITCODE" }

$hash = Get-FileHash -Algorithm SHA256 -LiteralPath $output
Write-Host "Build concluído: $output"
Write-Host "SHA-256: $($hash.Hash)"
