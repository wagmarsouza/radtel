$ErrorActionPreference = 'Stop'
$testsRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = Split-Path -Parent $testsRoot
$sourceRoot = Join-Path $projectRoot 'Source'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
$compiler = 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { $compiler = Join-Path $framework 'csc.exe' }
$output = Join-Path $testsRoot 'RadtelFirmwareExtractor.Tests.exe'
$sources = @(
    (Join-Path $sourceRoot 'Models.cs'),
    (Join-Path $sourceRoot 'IntelHex.cs'),
    (Join-Path $sourceRoot 'PeAnalyzer.cs'),
    (Join-Path $sourceRoot 'CandidateScanner.cs'),
    (Join-Path $sourceRoot 'PackageAnalyzer.cs'),
    (Join-Path $sourceRoot 'Comparison.cs'),
    (Join-Path $sourceRoot 'HexBinConverter.cs'),
    (Join-Path $sourceRoot 'Localization.cs'),
    (Join-Path $sourceRoot 'Reports.cs'),
    (Join-Path $testsRoot 'TestRunner.cs')
)
$arguments = @('/nologo', '/target:exe', '/platform:x86', '/optimize+', '/langversion:5', "/out:$output", "/reference:$(Join-Path $framework 'System.dll')", "/reference:$(Join-Path $framework 'System.Core.dll')") + $sources
& $compiler @arguments
if ($LASTEXITCODE -ne 0) { throw "Failed to compile tests: $LASTEXITCODE" }
& $output $projectRoot
if ($LASTEXITCODE -ne 0) { throw "Tests failed: $LASTEXITCODE" }
