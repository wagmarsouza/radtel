$ErrorActionPreference = 'Stop'
$testsRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = Split-Path -Parent $testsRoot
$sourceRoot = Join-Path $projectRoot 'Source-English'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
$csc = 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { $csc = Join-Path $framework 'csc.exe' }
$output = Join-Path $testsRoot 'RadtelUploader.English.Tests.exe'

$arguments = @(
    '/nologo', '/target:exe', '/platform:x86', '/optimize+', '/langversion:latest',
    "/out:$output",
    "/reference:$(Join-Path $framework 'System.dll')",
    "/reference:$(Join-Path $framework 'System.Core.dll')",
    (Join-Path $sourceRoot 'IntelHex.cs'),
    (Join-Path $sourceRoot 'FirmwarePolicy.cs'),
    (Join-Path $sourceRoot 'Protocol.cs'),
    (Join-Path $testsRoot 'TestRunner.cs')
)
& $csc @arguments
if ($LASTEXITCODE -ne 0) { throw "Failed to compile tests: $LASTEXITCODE" }
& $output $projectRoot
if ($LASTEXITCODE -ne 0) { throw "Tests failed: $LASTEXITCODE" }
