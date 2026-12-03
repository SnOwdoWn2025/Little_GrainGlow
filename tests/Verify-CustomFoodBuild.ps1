[CmdletBinding()]
param ()

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$projectRoot = Split-Path -Parent $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
$probeRoot = Join-Path ([IO.Path]::GetTempPath()) ('SuiGuang-FoodBuild-' + [Guid]::NewGuid().ToString('N'))
foreach ($flavor in @('internal', 'public')) {
    $probeDir = Join-Path $probeRoot $flavor
    [IO.Directory]::CreateDirectory($probeDir) | Out-Null
    $probeExe = Join-Path $probeDir 'probe.exe'
    $arguments = @('/nologo', '/noconfig', '/target:exe', '/langversion:5', '/codepage:65001',
        '/r:System.dll,System.Core.dll,System.Drawing.dll', "/out:$probeExe")
    if ($flavor -eq 'public') { $arguments += '/define:PUBLIC_RELEASE' }
    foreach ($source in @('src\BuildFeatures.cs', 'src\FoodCatalog.cs', 'src\CustomFoodLoader.cs', 'tests\CustomFoodBuildProbe.cs')) {
        $arguments += Join-Path $projectRoot $source
    }
    & $compiler @arguments
    if ($LASTEXITCODE -ne 0) { throw "Failed to compile $flavor probe." }
    & $probeExe $flavor
    if ($LASTEXITCODE -ne 0) { throw "Failed $flavor food build probe." }
}
Write-Output "Test fixtures: $probeRoot"
