[CmdletBinding()]
param (
    [Parameter(Mandatory = $true)]
    [string[]] $Sources,

    [string] $AssetsDir,

    [Parameter(Mandatory = $true)]
    [string] $OutputPath,

    [string] $Icon = (Join-Path $PSScriptRoot 'pet.ico'),

    # Internal builds retain custom foods; public builds only use bundled foods.
    [switch] $PublicRelease
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$frameworkRoot = Join-Path $env:WINDIR 'Microsoft.NET'
$compiler = @('Framework64', 'Framework') |
    ForEach-Object { Join-Path $frameworkRoot "$_\v4.0.30319\csc.exe" } |
    Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } |
    Select-Object -First 1
if (-not $compiler) {
    throw 'The .NET Framework C# compiler was not found.'
}

$sourcePaths = foreach ($source in $Sources) {
    if (-not (Test-Path -LiteralPath $source -PathType Leaf)) {
        throw "Source file not found: $source"
    }
    (Get-Item -LiteralPath $source).FullName
}

$assets = @()
if ($AssetsDir) {
    if (-not (Test-Path -LiteralPath $AssetsDir -PathType Container)) {
        throw "Assets directory not found: $AssetsDir"
    }
    $assets = @(Get-ChildItem -LiteralPath $AssetsDir -Filter '*.png' -File | Sort-Object Name)
}

$manifestPath = (Get-Item -LiteralPath (Join-Path $PSScriptRoot 'pet.manifest')).FullName
$iconPath = (Get-Item -LiteralPath $Icon).FullName
$exePath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputPath)
if ([IO.Path]::GetExtension($exePath) -ine '.exe') {
    throw "Output path must end in .exe: $OutputPath"
}
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($exePath)) | Out-Null

$compilerArguments = @(
    '/nologo'
    '/noconfig'
    '/target:winexe'
    '/platform:anycpu'
    '/langversion:5'
    '/codepage:65001'
    '/optimize+'
    '/r:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll'
    "/win32manifest:$manifestPath"
    "/win32icon:$iconPath"
    "/resource:$iconPath,SuiGuang.pet.ico"
    "/out:$exePath"
)
if ($PublicRelease) {
    $compilerArguments += '/define:PUBLIC_RELEASE'
}
$compilerArguments += foreach ($asset in $assets) {
    if ($asset.Name.Contains(',')) {
        throw "PNG names cannot contain commas: $($asset.Name)"
    }
    "/resource:$($asset.FullName),SuiGuang.$($asset.Name)"
}
$compilerArguments += $sourcePaths

& $compiler @compilerArguments
if ($LASTEXITCODE -ne 0) {
    throw "C# compilation failed with exit code $LASTEXITCODE."
}

Get-Item -LiteralPath $exePath
