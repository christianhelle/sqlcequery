[CmdletBinding()]
param (
    [Parameter(Mandatory)]
    [string] $ApplicationPath,

    [Parameter(Mandatory)]
    [string] $InstallerPath
)

$ErrorActionPreference = 'Stop'

$application = (Resolve-Path -LiteralPath $ApplicationPath).Path
$installer = (Resolve-Path -LiteralPath $InstallerPath).Path
$aboutVersion = [System.Reflection.AssemblyName]::GetAssemblyName($application).Version.ToString()
$installerInfo = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($installer)

foreach ($version in @($installerInfo.FileVersion, $installerInfo.ProductVersion)) {
    if ($version.Trim() -ne $aboutVersion) {
        throw "Installer version '$version' does not match About version '$aboutVersion' for $application"
    }
}

Write-Output "Installer and About versions match: $aboutVersion"
