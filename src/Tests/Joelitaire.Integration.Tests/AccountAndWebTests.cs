using System.Net;
using System.Net.Http.Json;
using Xunit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Joelitaire.Integration.Tests;

[Collection(ApiCollection.Name)]
public sealed class AccountAndWebTests(ApiFixture fixture)
{
    [SqlServerFact]
    public async Task Support_is_public_without_configuration()
    {
        using var client = fixture.CreatePlayerClient();
        var contact = await (await client.GetAsync("/api/account/support")).JsonAsync();
        Assert.Equal(System.Text.Json.JsonValueKind.Null, contact.GetProperty("email").ValueKind);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, contact.GetProperty("operatorName").ValueKind);
    }

    [SqlServerFact]
    public async Task Support_returns_only_configured_public_details()
    {
        using var host = fixture.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Support:Email"] = "support@example.test",
                ["Support:OperatorName"] = "Example Operator",
                ["Support:PrivateKey"] = "private",
            })));
        using var client = host.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://joelitaire.test"), AllowAutoRedirect = false });
        var contact = await (await client.GetAsync("/api/account/support")).JsonAsync();
        Assert.Equal("support@example.test", contact.GetProperty("email").GetString());
        Assert.Equal("Example Operator", contact.GetProperty("operatorName").GetString());
        Assert.Equal(2, contact.EnumerateObject().Count());
    }

    [SqlServerFact]
    public async Task Player_can_register_change_profile_and_password_and_sign_back_in()
    {
        using var client = fixture.CreatePlayerClient();
        var username = "account_" + Guid.NewGuid().ToString("N")[..12];
        await client.GetAsync("/api/account/session").StatusAsync(HttpStatusCode.Unauthorized);
        await client.PostAsJsonAsync("/api/account/register", new { username = "ab", password = "short" })
            .StatusAsync(HttpStatusCode.BadRequest);
        await client.PostAsJsonAsync("/api/account/register", new { username, password = ApiResponses.Password, email = "invalid" })
            .StatusAsync(HttpStatusCode.BadRequest);
        await client.RegisterAsync(username);
        var session = await (await client.GetAsync("/api/account/session")).JsonAsync();
        Assert.Equal(username, session.GetProperty("username").GetString());
        await client.PostAsync("/api/account/email/resend", null).StatusAsync(HttpStatusCode.NotFound);
        await client.PostAsJsonAsync("/api/account/email/confirm", new { }).StatusAsync(HttpStatusCode.NotFound);
        await client.PostAsJsonAsync("/api/account/register", new { username, password = ApiResponses.Password })
            .StatusAsync(HttpStatusCode.BadRequest);

        const string displayPath = "/api/account/display-name";
        await client.PostAsJsonAsync(displayPath, new { displayName = new string('x', 65) }).StatusAsync(HttpStatusCode.BadRequest);
        foreach (var name in new[] { "First name", "First name", "Changed name" })
        {
            var modified = await (await client.PostAsJsonAsync(displayPath, new { displayName = " " + name + " " })).JsonAsync();
            Assert.Equal(name, modified.GetProperty("displayName").GetString());
        }
        await client.PostAsJsonAsync(displayPath, new { displayName = "" }).StatusAsync(HttpStatusCode.OK);

        const string password = "new-joelitaire-test-password";
        await client.PostAsJsonAsync("/api/account/password", new { currentPassword = "short", newPassword = password })
            .StatusAsync(HttpStatusCode.BadRequest);
        await client.PostAsJsonAsync("/api/account/password", new { currentPassword = password, newPassword = password })
            .StatusAsync(HttpStatusCode.BadRequest);
        await client.PostAsJsonAsync("/api/account/password", new { currentPassword = ApiResponses.Password, newPassword = password })
            .StatusAsync(HttpStatusCode.NoContent);
        await client.PostAsync("/api/account/logout", null).StatusAsync(HttpStatusCode.NoContent);
        await client.GetAsync("/api/account/session").StatusAsync(HttpStatusCode.Unauthorized);
        await client.PostAsJsonAsync("/api/account/login", new { username, password = ApiResponses.Password })
            .StatusAsync(HttpStatusCode.Unauthorized);
        await client.PostAsJsonAsync("/api/account/login", new { username, password }).StatusAsync(HttpStatusCode.OK);
    }

    [SqlServerFact]
    public async Task Http_pipeline_enforces_api_version_and_request_header_and_exposes_public_status()
    {
        using var client = fixture.CreatePlayerClient();
        using var status = await client.GetAsync("/api/status");
        Assert.Equal(HttpStatusCode.OK, status.StatusCode);
        Assert.Equal("1.0", Assert.Single(status.Headers.GetValues("api-supported-versions")));
        Assert.Equal("nosniff", Assert.Single(status.Headers.GetValues("X-Content-Type-Options")));
        await client.GetAsync("/alive").StatusAsync(HttpStatusCode.OK);
        await client.GetAsync("/openapi/v1.json").StatusAsync(HttpStatusCode.OK);

        client.DefaultRequestHeaders.Add("X-Api-Version", "9");
        await client.GetAsync("/api/status").StatusAsync(HttpStatusCode.BadRequest);
        client.DefaultRequestHeaders.Remove("X-Api-Version");
        client.DefaultRequestHeaders.Remove("X-Joelitaire-Request");
        await client.PostAsJsonAsync("/api/solo/", new { drawCount = 1 }).StatusAsync(HttpStatusCode.Forbidden);
        await client.GetAsync("/api/realtime/events").StatusAsync(HttpStatusCode.Unauthorized);
    }
}
