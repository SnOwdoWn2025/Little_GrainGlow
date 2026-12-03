[CmdletBinding()]
param ()

# Runs actual internal/public builds. All fixtures and screenshots stay in a
# unique temporary directory. PetPreferences always uses temporary=true.
# Usage: powershell -ExecutionPolicy Bypass -File .\tests\Verify-PantryUI.ps1
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$projectRoot = Split-Path -Parent $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
$testRoot = Join-Path ([IO.Path]::GetTempPath()) ('SuiGuang-PantryUI-' + [Guid]::NewGuid().ToString('N'))
$sources = @(Get-ChildItem (Join-Path $projectRoot 'src') -Filter '*.cs' -File | Select-Object -ExpandProperty FullName)
foreach ($flavor in @('internal', 'public')) {
    $testDir = Join-Path $testRoot $flavor
    [IO.Directory]::CreateDirectory($testDir) | Out-Null
    $application = Join-Path $testDir 'SuiGuang.exe'
    & (Join-Path $projectRoot 'build.ps1') -Sources $sources -AssetsDir (Join-Path $projectRoot 'assets') -OutputPath $application -PublicRelease:($flavor -eq 'public') | Out-Null
    $runner = Join-Path $testDir 'PantryUIProbe.exe'
    & $compiler /nologo /noconfig /target:exe /langversion:5 /codepage:65001 /r:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll "/out:$runner" (Join-Path $PSScriptRoot 'PantryUIProbe.cs')
    if ($LASTEXITCODE -ne 0) { throw "Failed to compile $flavor pantry probe." }
    & $runner $flavor $application
    if ($LASTEXITCODE -ne 0) { throw "Failed $flavor pantry UI probe. Fixtures: $testRoot" }
}
Write-Output "Pantry screenshots and isolated builds: $testRoot"
