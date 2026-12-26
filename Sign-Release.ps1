# Optional publisher tool. Requires a previously provisioned certificate with a private key.
[CmdletBinding(SupportsShouldProcess=$true, ConfirmImpact='High')]
param(
    [Parameter(Mandatory=$true)][ValidateSet('Launcher','Setup')][string]$Target,
    [Parameter(Mandatory=$true)][ValidatePattern('^[A-Fa-f0-9]{40}$')][string]$Thumbprint,
    [uri]$TimestampServer
)
$ErrorActionPreference='Stop'
$relative = if ($Target -eq 'Launcher') {'OrbitDock.exe'} else {'installer\OrbitDock-Setup.exe'}
$file = Get-Item -LiteralPath (Join-Path $PSScriptRoot $relative)
if ($file.Attributes -band [IO.FileAttributes]::ReparsePoint) {throw 'Choose a regular release file.'}
$certs = @(Get-ChildItem -Path Cert:\CurrentUser\My -CodeSigningCert | Where-Object {
    $_.Thumbprint -eq $Thumbprint -and $_.HasPrivateKey
})
if ($certs.Count -ne 1) { throw 'A matching code signing certificate with a private key is required.' }
$cert = $certs[0]
if (-not $cert.Verify()) {throw 'Windows could not validate the signing certificate.'}
if ((Get-AuthenticodeSignature -LiteralPath $file.FullName).Status -ne 'NotSigned') {
    throw 'Sign a fresh unsigned build. Existing signatures are not replaced.'
}
$options = @{ LiteralPath=$file.FullName; Certificate=$cert; HashAlgorithm='SHA256' }
if ($TimestampServer) {
    if (-not $TimestampServer.IsAbsoluteUri -or $TimestampServer.Scheme -notin @('http','https')) {
        throw 'Supply a timestamp service URL from your certificate provider.'
    }
    $options.TimestampServer=$TimestampServer.AbsoluteUri
}
if ($PSCmdlet.ShouldProcess($file.FullName, "Sign with $($cert.Subject)")) {
    $null = Set-AuthenticodeSignature @options
    $verified = Get-AuthenticodeSignature -LiteralPath $file.FullName
    if ($verified.Status -ne 'Valid' -or $verified.SignerCertificate.Thumbprint -ne $cert.Thumbprint) {
        throw 'Signature verification failed. Do not distribute this file.'
    }
    if ($TimestampServer -and -not $verified.TimeStamperCertificate) {
        throw 'Timestamp missing. Check your provider and rebuild before distribution.'
    }
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        [pscustomobject]@{
            Path=$file.FullName
            SignerCertificateSHA256=[BitConverter]::ToString($sha.ComputeHash($cert.RawData)).Replace('-','')
            FileSHA256=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
        }
    } finally { $sha.Dispose() }
}
