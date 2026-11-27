$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
& (Join-Path $projectRoot 'Source-PT-BR\Build.ps1')
& (Join-Path $projectRoot 'Source-English\Build.ps1')

$release = Join-Path $projectRoot 'Release'
$names = @('Radtel_RT-1000_Universal_Uploader_PT-BR.exe', 'Radtel_RT-1000_Universal_Uploader_EN.exe')
$manifest = foreach ($name in $names) {
    $path = Join-Path $release $name
    if (-not (Test-Path -LiteralPath $path)) { throw "Missing build output: $name" }
    "{0}  {1}" -f (Get-FileHash -Algorithm SHA256 -LiteralPath $path).Hash, $name
}
$manifest | Set-Content -LiteralPath (Join-Path $release 'SHA256SUMS.txt') -Encoding ascii
