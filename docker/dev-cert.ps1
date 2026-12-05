[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$Password
)

$ErrorActionPreference = 'Stop'
$certificateDirectory = Join-Path $PSScriptRoot 'certs'
$certificatePath = Join-Path $certificateDirectory 'hrm-dev.pfx'

New-Item -ItemType Directory -Force -Path $certificateDirectory | Out-Null
$certificate = New-SelfSignedCertificate `
    -Type Custom `
    -Subject 'CN=HRM Development' `
    -DnsName 'localhost', 'api', 'ui' `
    -KeyAlgorithm RSA `
    -KeyLength 2048 `
    -KeyExportPolicy Exportable `
    -CertStoreLocation 'Cert:\CurrentUser\My' `
    -NotAfter (Get-Date).AddYears(1)

Export-PfxCertificate -Cert $certificate -FilePath $certificatePath `
    -Password (ConvertTo-SecureString $Password -AsPlainText -Force) | Out-Null

Write-Host "Development certificate created at $certificatePath"
