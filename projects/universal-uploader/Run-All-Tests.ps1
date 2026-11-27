$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
& (Join-Path $projectRoot 'Tests-PT-BR\Run-Tests.ps1')
& (Join-Path $projectRoot 'Tests-English\Run-Tests.ps1')
