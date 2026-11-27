param([string]$Configuration = 'Release')

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$sourceRoot = Join-Path $projectRoot 'Source'
$outputDir = Join-Path $projectRoot 'Release'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
$compiler = 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { $compiler = Join-Path $framework 'csc.exe' }
if (-not (Test-Path -LiteralPath $compiler)) { throw 'C# compiler not found.' }

New-Item -ItemType Directory -Force -Path $outputDir | Out-Null
$sources = Get-ChildItem -LiteralPath $sourceRoot -Filter '*.cs' -File | Select-Object -ExpandProperty FullName
$references = @('System.dll', 'System.Core.dll', 'System.Drawing.dll', 'System.Windows.Forms.dll') | ForEach-Object { Join-Path $framework $_ }

function Build-Variant([string]$Name, [string]$Define) {
    $output = Join-Path $outputDir $Name
    $arguments = @('/nologo', '/target:winexe', '/platform:x86', '/optimize+', '/langversion:5', "/out:$output")
    if ($Define) { $arguments += "/define:$Define" }
    foreach ($reference in $references) { $arguments += "/reference:$reference" }
    $arguments += $sources
    & $compiler @arguments
    if ($LASTEXITCODE -ne 0) { throw "Build failed for $Name`: $LASTEXITCODE" }
    $hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $output).Hash
    Write-Host "$Name  $hash"
}

Build-Variant 'Radtel_RT-1000_Firmware_Package_Extractor_PT-BR.exe' 'DEFAULT_PT'
Build-Variant 'Radtel_RT-1000_Firmware_Package_Extractor_EN.exe' ''

$manifest = Get-ChildItem -LiteralPath $outputDir -Filter 'Radtel_RT-1000_Firmware_Package_Extractor_*.exe' | Sort-Object Name | ForEach-Object {
    "{0}  {1}" -f (Get-FileHash -Algorithm SHA256 -LiteralPath $_.FullName).Hash, $_.Name
}
$manifest | Set-Content -LiteralPath (Join-Path $outputDir 'SHA256SUMS.txt') -Encoding ascii
