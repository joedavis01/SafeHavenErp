<#
.SYNOPSIS
    Creates the self-signed ClickOnce signing certificate (CLAUDE.md §6). Run once, on the dev PC.

.DESCRIPTION
    Writes DurablastErp-Signing.pfx (private key, password-protected) and DurablastErp-Signing.cer (public) to
    -OutputFolder. Keep the .pfx and its password somewhere safe OUTSIDE the repo: signing a later release with a
    different certificate can force every workstation to reinstall. The .cer goes to every workstation
    (Group Policy, or tools\Install-ClickOnceCertificate.ps1).

.EXAMPLE
    .\tools\New-ClickOnceCertificate.ps1 -Publisher "Durablast" -OutputFolder "D:\Secure\DurablastERP"
#>
param(
    [string] $Publisher = 'Durablast',
    [Parameter(Mandatory)] [string] $OutputFolder
)

$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force -Path $OutputFolder | Out-Null

$cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject "CN=$Publisher" `
    -KeyAlgorithm RSA -KeyLength 3072 -HashAlgorithm SHA256 `
    -CertStoreLocation Cert:\CurrentUser\My -NotAfter (Get-Date).AddYears(10)

$pfxPath = Join-Path $OutputFolder 'DurablastErp-Signing.pfx'
$cerPath = Join-Path $OutputFolder 'DurablastErp-Signing.cer'
$password = Read-Host -AsSecureString 'PFX password'

Export-PfxCertificate -Cert $cert -FilePath $pfxPath -Password $password | Out-Null
Export-Certificate -Cert $cert -FilePath $cerPath | Out-Null

Write-Host "Thumbprint : $($cert.Thumbprint)"
Write-Host "Private key: $pfxPath   (back it up; never commit it)"
Write-Host "Public cert: $cerPath   (install on every workstation)"
Write-Host 'Next: Publish > Settings > Sign the ClickOnce manifests > Select from file > the .pfx above.'
