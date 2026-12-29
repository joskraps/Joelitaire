using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Joelitaire.Foundations.Mailing;
using Joelitaire.Foundations.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Xunit;

namespace Joelitaire.Foundations.Tests;

public sealed class MailAndTelemetryTests
{
    [Theory]
    [InlineData("Mail:Host", " ")]
    [InlineData("Mail:Port", "0")]
    [InlineData("Mail:Port", "65536")]
    [InlineData("Mail:From", "<>")]
    public async Task Invalid_smtp_settings_fail_on_host_start(string key, string value)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration[key] = value;
        builder.Services.AddJoelitaireMail(builder.Configuration);
        await using var app = builder.Build();

        var failure = await Assert.ThrowsAsync<OptionsValidationException>(() => app.StartAsync());
        Assert.Contains(key, failure.Message);
    }

    [Fact]
    public async Task Smtp_service_sends_an_html_message_to_the_configured_server()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var mail = SendMailAsync(port, timeout.Token);
        using var peer = await listener.AcceptTcpClientAsync(timeout.Token);
        await using var socket = peer.GetStream();
        using var reader = new StreamReader(socket, Encoding.ASCII, leaveOpen: true);
        await using var writer = new StreamWriter(socket, Encoding.ASCII, leaveOpen: true)
        {
            AutoFlush = true,
            NewLine = "\r\n",
        };

        await writer.WriteLineAsync("220 loopback SMTP");
        Assert.StartsWith("EHLO ", await reader.ReadLineAsync(timeout.Token));
        await writer.WriteLineAsync("250 loopback");
        Assert.StartsWith("MAIL FROM:<accounts@example.test>", await reader.ReadLineAsync(timeout.Token));
        await writer.WriteLineAsync("250 Sender accepted");
        Assert.StartsWith("RCPT TO:<player@example.test>", await reader.ReadLineAsync(timeout.Token));
        await writer.WriteLineAsync("250 Recipient accepted");
        Assert.Equal("DATA", await reader.ReadLineAsync(timeout.Token));
        await writer.WriteLineAsync("354 End with a period");
        var mime = new List<string>();
        while (await reader.ReadLineAsync(timeout.Token) is { } line && line != ".") mime.Add(line);
        Assert.Contains("Subject: Confirm your account", mime);
        Assert.Contains(mime, line => line.Contains("<p>Confirm</p>", StringComparison.Ordinal));
        await writer.WriteLineAsync("250 Accepted");
        Assert.Equal("QUIT", await reader.ReadLineAsync(timeout.Token));
        await writer.WriteLineAsync("221 Closing connection");
        await mail;
    }

    [Fact]
    public async Task Observability_exports_api_signals_and_a_separate_metrics_stream()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var receiverBuilder = WebApplication.CreateSlimBuilder();
        receiverBuilder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var receiver = receiverBuilder.Build();
        var received = new ConcurrentDictionary<string, int>();
        receiver.MapPost("/{**path}", async (HttpRequest request) =>
        {
            using var payload = new MemoryStream();
            await request.Body.CopyToAsync(payload, timeout.Token);
            received[request.Path] = (int)payload.Length;
        });
        await receiver.StartAsync(timeout.Token);
        var address = receiver.Urls.Single();

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"] = "";
        builder.Configuration["OpenTelemetryOptions:Exporter:Otlp:Enabled"] = "true";
        builder.Configuration["OpenTelemetryOptions:Exporter:Otlp:Endpoint"] = address;
        builder.Configuration["OpenTelemetryOptions:Exporter:Otlp:Protocol"] = "http/protobuf";
        builder.Configuration["OpenTelemetryOptions:Exporter:Prometheus:Endpoint"] = address + "/prometheus/v1/metrics";
        builder.AddWebObservability();
        await using var app = builder.Build();
        app.UseWebObservability();
        app.MapGet("/probe", () => "ready");
        await app.StartAsync(timeout.Token);
        using var client = app.GetTestClient();
        Assert.Equal("ready", await client.GetStringAsync("/probe", timeout.Token));
        app.Logger.LogWarning("Joelitaire test warning for the configured OTLP sink.");
        Assert.True(app.Services.GetRequiredService<TracerProvider>().ForceFlush());
        Assert.True(app.Services.GetRequiredService<MeterProvider>().ForceFlush());

        var paths = new[] { "/v1/traces", "/v1/metrics", "/v1/logs", "/prometheus/v1/metrics" };
        while (paths.Any(path => !received.ContainsKey(path))) await Task.Delay(25, timeout.Token);
        Assert.All(paths, path => Assert.True(received[path] > 0, path));
    }

    private static async Task SendMailAsync(int port, CancellationToken cancellation)
    {
        var settings = new ConfigurationManager
        {
            ["Mail:Host"] = "127.0.0.1",
            ["Mail:Port"] = port.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["Mail:From"] = "accounts@example.test",
            ["Mail:UseTls"] = "false",
        };
        var services = new ServiceCollection();
        services.AddJoelitaireMail(settings);
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IEmailDelivery>().DeliverAsync(
            new("player@example.test", "Confirm your account", "<p>Confirm</p>"), cancellation);
    }
}
