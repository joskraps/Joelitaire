#Requires -Version 7.0
#Requires -RunAsAdministrator
param(
    [string] $User = [Security.Principal.WindowsIdentity]::GetCurrent().Name,
    [string] $CertificateDirectory = (Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Joelitaire/https')
)

$ErrorActionPreference = 'Stop'
$binding = 'joelitaire.localhost:443'
$url = "https://$binding/"
$appId = '{ae68429d-f4b2-4826-a48b-0865816c43ed}'
$certificate = [System.Security.Cryptography.X509Certificates.X509Certificate2]::CreateFromPemFile(
    (Join-Path $CertificateDirectory 'joelitaire.pem'),
    (Join-Path $CertificateDirectory 'joelitaire-key.pem'))
try {
    if ($certificate.Subject -ne 'CN=joelitaire.localhost') { throw 'Unexpected certificate subject.' }
    $existing = netsh.exe http show sslcert "hostnameport=$binding" | Out-String
    $exists = $LASTEXITCODE -eq 0
    if ($exists -and $existing -notmatch [regex]::Escape($appId)) {
        throw "An unrelated SSL binding already exists for $binding."
    }
    if (!$exists -or $existing -notmatch [regex]::Escape($certificate.Thumbprint)) {
        $password = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
        $pfx = $certificate.Export([Security.Cryptography.X509Certificates.X509ContentType]::Pfx, $password)
        $flags = [Security.Cryptography.X509Certificates.X509KeyStorageFlags]::MachineKeySet -bor
            [Security.Cryptography.X509Certificates.X509KeyStorageFlags]::PersistKeySet
        $machineCertificate = [Security.Cryptography.X509Certificates.X509CertificateLoader]::LoadPkcs12($pfx, $password, $flags)
        $store = [Security.Cryptography.X509Certificates.X509Store]::new('My', 'LocalMachine')
        try {
            $store.Open([Security.Cryptography.X509Certificates.OpenFlags]::ReadWrite)
            $store.Add($machineCertificate)
        } finally {
            $store.Dispose()
            $machineCertificate.Dispose()
        }
        $verb = if ($exists) { 'update' } else { 'add' }
        netsh.exe http $verb sslcert "hostnameport=$binding" "certhash=$($certificate.Thumbprint)" "appid=$appId" certstorename=MY
        if ($LASTEXITCODE) { throw "Could not configure the Joelitaire SSL binding." }
    }

    $reservation = netsh.exe http show urlacl "url=$url" | Out-String
    if ($reservation -notmatch [regex]::Escape($url)) {
        netsh.exe http add urlacl "url=$url" "user=$User" listen=yes delegate=no
        if ($LASTEXITCODE) { throw 'Could not reserve the Joelitaire URL.' }
    } elseif ($reservation -notmatch [regex]::Escape($User)) {
        throw "The Joelitaire URL is already reserved for a different account."
    }

    Set-Content -LiteralPath (Join-Path $CertificateDirectory 'httpsys.enabled') -Value $certificate.Thumbprint
    Write-Output 'Joelitaire can now share port 443 through its own hostname binding.'
}
finally {
    $certificate.Dispose()
}
