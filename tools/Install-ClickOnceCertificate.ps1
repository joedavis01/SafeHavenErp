#Requires -RunAsAdministrator
<#
.SYNOPSIS
    Makes this PC trust the Durablast ERP ClickOnce signing certificate. Run once per workstation (no domain).
    On a domain, push the .cer with Group Policy instead (Computer Configuration > Policies > Windows Settings >
    Security Settings > Public Key Policies: Trusted Root Certification Authorities and Trusted Publishers).

.EXAMPLE
    .\Install-ClickOnceCertificate.ps1 -CertificatePath "\\SERVER\Share\DurablastERP\DurablastErp-Signing.cer"
#>
param(
    [Parameter(Mandatory)] [string] $CertificatePath
)

$ErrorActionPreference = 'Stop'
Import-Certificate -FilePath $CertificatePath -CertStoreLocation Cert:\LocalMachine\Root | Out-Null
Import-Certificate -FilePath $CertificatePath -CertStoreLocation Cert:\LocalMachine\TrustedPublisher | Out-Null
Write-Host 'Certificate trusted. Durablast ERP will install without the "unknown publisher" warning.'
