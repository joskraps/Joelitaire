#Requires -Version 7.0
$ErrorActionPreference = 'Stop'

if (-not $IsWindows) {
    throw 'This setup script uses the Windows current-user certificate store.'
}

$directory = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Joelitaire/https'
$certificatePath = Join-Path $directory 'joelitaire.pem'
$keyPath = Join-Path $directory 'joelitaire-key.pem'
New-Item -ItemType Directory -Path $directory -Force | Out-Null

$trust = [System.Security.Cryptography.X509Certificates.X509Store]::new('Root', 'CurrentUser')
$trust.Open([System.Security.Cryptography.X509Certificates.OpenFlags]::ReadWrite)
$certificate = $null
$rsa = $null
try {
    if ((Test-Path -LiteralPath $certificatePath) -and (Test-Path -LiteralPath $keyPath)) {
        $certificate = [System.Security.Cryptography.X509Certificates.X509Certificate2]::CreateFromPemFile(
            $certificatePath, $keyPath)
        if ($certificate.NotAfter -le (Get-Date).AddDays(14)) {
            $certificate.Dispose()
            $certificate = $null
        }
    }

    if ($null -eq $certificate) {
        $rsa = [System.Security.Cryptography.RSA]::Create(3072)
        $request = [System.Security.Cryptography.X509Certificates.CertificateRequest]::new(
            'CN=joelitaire.localhost', $rsa, [System.Security.Cryptography.HashAlgorithmName]::SHA256,
            [System.Security.Cryptography.RSASignaturePadding]::Pkcs1)
        $names = [System.Security.Cryptography.X509Certificates.SubjectAlternativeNameBuilder]::new()
        $names.AddDnsName('joelitaire.localhost')
        $names.AddDnsName('localhost')
        $names.AddIpAddress([System.Net.IPAddress]::Loopback)
        $names.AddIpAddress([System.Net.IPAddress]::IPv6Loopback)
        $request.CertificateExtensions.Add($names.Build())
        $request.CertificateExtensions.Add(
            [System.Security.Cryptography.X509Certificates.X509BasicConstraintsExtension]::new($false, $false, 0, $true))
        $usage = [System.Security.Cryptography.OidCollection]::new()
        [void]$usage.Add([System.Security.Cryptography.Oid]::new('1.3.6.1.5.5.7.3.1'))
        $request.CertificateExtensions.Add(
            [System.Security.Cryptography.X509Certificates.X509EnhancedKeyUsageExtension]::new($usage, $true))
        $now = [DateTimeOffset]::UtcNow
        $certificate = $request.CreateSelfSigned($now.AddMinutes(-5), $now.AddMonths(12))
        [IO.File]::WriteAllText($certificatePath, $certificate.ExportCertificatePem())
        [IO.File]::WriteAllText($keyPath, $rsa.ExportPkcs8PrivateKeyPem())
    }

    if ($trust.Certificates.Thumbprint -notcontains $certificate.Thumbprint) {
        $publicCertificate = [System.Security.Cryptography.X509Certificates.X509CertificateLoader]::LoadCertificate(
            $certificate.RawData)
        try { $trust.Add($publicCertificate) } finally { $publicCertificate.Dispose() }
    }

    if ($trust.Certificates.Thumbprint -notcontains $certificate.Thumbprint) {
        throw 'The Joelitaire development certificate was not trusted.'
    }
    Write-Output 'Joelitaire HTTPS certificate is ready in the Windows current-user store.'
}
finally {
    if ($certificate) { $certificate.Dispose() }
    if ($rsa) { $rsa.Dispose() }
    $trust.Dispose()
}
