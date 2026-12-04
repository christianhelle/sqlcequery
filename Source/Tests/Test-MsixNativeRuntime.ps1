[CmdletBinding()]
param (
    [Parameter(Mandatory)]
    [string] $PackagePath,

    [Parameter(Mandatory)]
    [ValidateSet('x86', 'x64')]
    [string] $Platform
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem

$nativeDirectory = if ($Platform -eq 'x64') { 'amd64' } else { 'x86' }
$nativeFiles = @(
    'sqlceca40.dll',
    'sqlcecompact40.dll',
    'sqlceer40EN.dll',
    'sqlceme40.dll',
    'sqlceqp40.dll',
    'sqlcese40.dll',
    'Microsoft.VC90.CRT/Microsoft.VC90.CRT.manifest',
    'Microsoft.VC90.CRT/msvcr90.dll'
)

$package = [System.IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $PackagePath).Path)
try {
    $missing = @($nativeFiles | Where-Object { -not $package.GetEntry("Editor/$nativeDirectory/$_") })
    if ($missing.Count -gt 0) {
        throw "MSIX package is missing $nativeDirectory SQL CE 4.0 runtime files: $($missing -join ', ')"
    }
}
finally {
    $package.Dispose()
}
