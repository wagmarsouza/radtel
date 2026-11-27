param(
    [Parameter(Mandatory=$true)][string]$PackagePath,
    [Parameter(Mandatory=$true)][string]$ReferenceHex,
    [string]$OutputDirectory
)

$ErrorActionPreference = 'Stop'
$testsRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = Split-Path -Parent $testsRoot
$repoRoot = Split-Path -Parent (Split-Path -Parent $projectRoot)
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $projectRoot 'PrivateResults' }
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
$compiler = 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { $compiler = Join-Path $framework 'csc.exe' }
$sourceRoot = Join-Path $projectRoot 'Source'
$output = Join-Path $testsRoot 'PrivateValidator.exe'
$sources = @(
    (Join-Path $sourceRoot 'Models.cs'), (Join-Path $sourceRoot 'IntelHex.cs'), (Join-Path $sourceRoot 'PeAnalyzer.cs'),
    (Join-Path $sourceRoot 'CandidateScanner.cs'), (Join-Path $sourceRoot 'PackageAnalyzer.cs'), (Join-Path $sourceRoot 'Comparison.cs'),
    (Join-Path $sourceRoot 'Localization.cs'), (Join-Path $sourceRoot 'Reports.cs'), (Join-Path $testsRoot 'PrivateValidator.cs')
)
$arguments = @('/nologo', '/target:exe', '/platform:x86', '/optimize+', '/langversion:5', "/out:$output", "/reference:$(Join-Path $framework 'System.dll')", "/reference:$(Join-Path $framework 'System.Core.dll')") + $sources
& $compiler @arguments
if ($LASTEXITCODE -ne 0) { throw "Failed to compile private validator: $LASTEXITCODE" }
& $output (Resolve-Path -LiteralPath $PackagePath).Path (Resolve-Path -LiteralPath $ReferenceHex).Path $OutputDirectory
if ($LASTEXITCODE -ne 0) { throw "Private validation failed: $LASTEXITCODE" }
