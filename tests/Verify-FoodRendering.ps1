[CmdletBinding()]
param ()

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$projectRoot = Split-Path -Parent $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
$testDir = Join-Path ([IO.Path]::GetTempPath()) ('SuiGuang-FoodRender-' + [Guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($testDir) | Out-Null
$application = Join-Path $testDir 'SuiGuang.exe'
$sources = @(Get-ChildItem (Join-Path $projectRoot 'src') -Filter '*.cs' -File | Select-Object -ExpandProperty FullName)
# Public build guarantees bundled artwork even if the developer has local overrides.
& (Join-Path $projectRoot 'build.ps1') -Sources $sources -AssetsDir (Join-Path $projectRoot 'assets') -OutputPath $application -PublicRelease | Out-Null
$runner = Join-Path $testDir 'FoodRenderProbe.exe'
& $compiler /nologo /noconfig /target:exe /langversion:5 /codepage:65001 /r:System.dll,System.Core.dll,System.Drawing.dll "/out:$runner" (Join-Path $PSScriptRoot 'FoodRenderProbe.cs')
if ($LASTEXITCODE -ne 0) { throw 'Failed to compile food rendering probe.' }
& $runner $application
if ($LASTEXITCODE -ne 0) { throw "Food rendering regression. Build: $testDir" }
Write-Output "Isolated rendering build: $testDir"
