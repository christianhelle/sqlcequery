[CmdletBinding()]
param (
    [Parameter(Mandatory)]
    [string] $ManifestPath,

    [Parameter(Mandatory)]
    [string[]] $PackagePath
)

$ErrorActionPreference = "Stop"

Import-Module Microsoft.PowerShell.Security

[xml]$manifest = Get-Content -LiteralPath $ManifestPath -Raw
$publisher = $manifest.Package.Identity.Publisher
if ([string]::IsNullOrWhiteSpace($publisher)) {
    throw "Package publisher not found in $ManifestPath"
}

$packages = foreach ($path in $PackagePath) {
    (Resolve-Path -LiteralPath $path).Path
}

$windowsKitsBin = Join-Path ${env:ProgramFiles(x86)} "Windows Kits\10\bin"
$signTool = Get-ChildItem -Path $windowsKitsBin -Filter "SignTool.exe" -File -Recurse |
    Where-Object { $_.Directory.Name -eq "x64" -and $_.Directory.Parent.Name -as [version] } |
    Sort-Object { [version]$_.Directory.Parent.Name } -Descending |
    Select-Object -First 1
if (-not $signTool) {
    throw "SignTool.exe was not found in the Windows SDK."
}

$certificate = New-SelfSignedCertificate `
    -Type CodeSigningCert `
    -Subject $publisher `
    -CertStoreLocation Cert:\CurrentUser\My

try {
    foreach ($package in $packages) {
        & $signTool.FullName sign /fd SHA256 /sha1 $certificate.Thumbprint $package
        if ($LASTEXITCODE -ne 0) {
            throw "SignTool failed for $package with exit code $LASTEXITCODE."
        }

        Export-Certificate -Cert $certificate -FilePath "$package.cer" -Force | Out-Null
        if (-not (Test-Path -LiteralPath "$package.cer" -PathType Leaf)) {
            throw "Certificate export failed for $package."
        }
    }
}
finally {
    Remove-Item -LiteralPath "Cert:\CurrentUser\My\$($certificate.Thumbprint)" -DeleteKey -Force
}
