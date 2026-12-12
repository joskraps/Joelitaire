using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Joelitaire.Integration.Tests;

public sealed class LocalFrontendProxyTests
{
    [Fact]
    public async Task Loopback_proxy_preserves_the_request_host_and_rejects_unknown_hosts()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var frontend = builder.Build();
        frontend.MapGet("/api/probe", (Microsoft.AspNetCore.Http.HttpRequest request) => request.Host.Value);
        await frontend.StartAsync();

        using var files = new TestCertificate();
        var options = new LocalFrontendProxyOptions(files.CertificatePath, files.KeyPath, false,
            "https://127.0.0.1:0", frontend.Urls.Single() + "/");
        await using var proxy = new LocalFrontendProxy(NullLogger<LocalFrontendProxy>.Instance, options);
        await proxy.StartAsync(CancellationToken.None);
        var address = Assert.IsType<string>(proxy.Address);

        using var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (_, certificate, _, _) =>
                certificate?.Thumbprint == files.Thumbprint,
        };
        using var client = new HttpClient(handler) { BaseAddress = new Uri(address) };
        client.DefaultRequestHeaders.Host = "joelitaire.localhost";
        Assert.Equal("joelitaire.localhost", await client.GetStringAsync("/api/probe"));

        client.DefaultRequestHeaders.Host = "unrelated.example";
        using var unknownHost = await client.GetAsync("/api/probe");
        Assert.Equal(HttpStatusCode.NotFound, unknownHost.StatusCode);

        await using var conflict = new LocalFrontendProxy(NullLogger<LocalFrontendProxy>.Instance,
            options with { ListenUrl = address });
        await conflict.StartAsync(CancellationToken.None);
        Assert.Null(conflict.Address);
        await conflict.StopAsync(CancellationToken.None);
        await proxy.StopAsync(CancellationToken.None);
    }

    private sealed class TestCertificate : IDisposable
    {
        internal string CertificatePath { get; } = Path.GetTempFileName();
        internal string KeyPath { get; } = Path.GetTempFileName();
        internal string Thumbprint { get; }

        internal TestCertificate()
        {
            using var key = RSA.Create(2048);
            var request = new CertificateRequest("CN=joelitaire.localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            var now = DateTimeOffset.UtcNow;
            using var certificate = request.CreateSelfSigned(now.AddMinutes(-1), now.AddMinutes(30));
            Thumbprint = certificate.Thumbprint;
            File.WriteAllText(CertificatePath, certificate.ExportCertificatePem());
            File.WriteAllText(KeyPath, key.ExportPkcs8PrivateKeyPem());
        }

        public void Dispose()
        {
            File.Delete(CertificatePath);
            File.Delete(KeyPath);
        }
    }
}
