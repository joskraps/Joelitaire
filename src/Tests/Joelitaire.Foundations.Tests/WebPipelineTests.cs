using System.Net;
using System.Net.Http.Json;
using Joelitaire.Foundations.Core;
using Joelitaire.Foundations.Security;
using Joelitaire.Foundations.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace Joelitaire.Foundations.Tests;

public sealed class WebPipelineTests
{
    [Fact]
    public async Task Web_pipeline_maps_core_exceptions_and_rejects_foreign_hub_origins()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.WebHost.UseTestServer();
        builder.Configuration["OpenTelemetryOptions:Enabled"] = "false";
        builder.Configuration["Web:AllowedOrigins:0"] = "https://allowed.example";
        builder.Configuration["Web:Cultures:0"] = "fr-FR";
        builder.Configuration["Web:TrustedProxies:0"] = "192.0.2.1";
        builder.AddJoelitaireWeb();
        PlayerSecurity.AddSecurity(builder);
        await using var app = builder.Build();
        app.UseJoelitaireWeb();
        app.MapGet("/api/errors/{kind}", (string kind) => Respond(kind));
        await app.StartAsync();
        using var client = app.GetTestClient();

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/errors/missing")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/errors/forbidden")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/errors/unauthorized")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/errors/bad")).StatusCode);
        Assert.Equal(HttpStatusCode.InternalServerError, (await client.GetAsync("/api/errors/unexpected")).StatusCode);

        client.DefaultRequestHeaders.Add("X-Joelitaire-Request", "1");
        client.DefaultRequestHeaders.Add("Origin", "https://elsewhere.example");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/realtime/hub/negotiate", new { })).StatusCode);
        client.DefaultRequestHeaders.Remove("Origin");
        client.DefaultRequestHeaders.Add("Origin", "https://allowed.example");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/realtime/hub/negotiate", new { })).StatusCode);
        using var status = await client.GetAsync("/alive");
        Assert.Equal("fr-FR", Assert.Single(status.Content.Headers.ContentLanguage));
    }

    [Fact]
    public void Deployment_requires_a_valid_signing_key()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        Assert.Throws<InvalidOperationException>(() => PlayerSecurity.AddSecurity(builder));
        builder.Configuration["Auth:SigningKey"] = Convert.ToBase64String(new byte[31]);
        Assert.Throws<InvalidOperationException>(() => PlayerSecurity.AddSecurity(builder));
        builder.Configuration["Auth:SigningKey"] = Convert.ToBase64String(new byte[32]);
        PlayerSecurity.AddSecurity(builder);
    }

    private static IResult Respond(string kind) => throw kind switch
    {
        "missing" => new NotFoundException("Missing item."),
        "forbidden" => new ForbiddenException("Forbidden item."),
        "unauthorized" => new UnauthorizedException("Unauthorized item."),
        "bad" => new BadHttpRequestException("Bad request."),
        _ => new InvalidOperationException("Unexpected error."),
    };
}
