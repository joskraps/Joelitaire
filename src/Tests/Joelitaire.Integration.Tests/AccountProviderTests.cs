using System.Net;
using System.Net.Http.Json;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Joelitaire.Foundations.Security;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.WebUtilities;
using Xunit;

namespace Joelitaire.Integration.Tests;

[Collection(ApiCollection.Name)]
public sealed class AccountProviderTests(ApiFixture fixture)
{
    [SqlServerFact]
    public async Task Confirmation_blocks_gameplay_until_verified_and_resending_recovers_delivery()
    {
        var email = $"{Guid.NewGuid():N}@example.test";
        using var providers = new AccountTestProviders(fixture, email, requireEmail: true);
        using var client = providers.CreateClient();
        await client.RegisterAsync();

        await client.GetAsync("/api/solo/daily/").StatusAsync(HttpStatusCode.Forbidden);
        await client.PostAsJsonAsync("/api/account/email", new { email = "invalid" }).StatusAsync(HttpStatusCode.BadRequest);
        await client.PostAsync("/api/account/email/resend", null).StatusAsync(HttpStatusCode.BadRequest);
        providers.Mail.FailDelivery = true;
        var changed = await (await client.PostAsJsonAsync("/api/account/email", new { email })).JsonAsync();
        Assert.False(changed.GetProperty("sent").GetBoolean());
        await client.PostAsync("/api/account/email/resend", null).StatusAsync(HttpStatusCode.ServiceUnavailable);
        providers.Mail.FailDelivery = false;
        await client.PostAsync("/api/account/email/resend", null).StatusAsync(HttpStatusCode.NoContent);
        var confirmation = providers.Mail.Confirmation(email);
        var user = confirmation["user"].ToString();
        var token = confirmation["token"].ToString();
        await client.PostAsJsonAsync("/api/account/email/confirm", new { }).StatusAsync(HttpStatusCode.BadRequest);
        await client.PostAsJsonAsync("/api/account/email/confirm", new { user, token = "invalid" })
            .StatusAsync(HttpStatusCode.BadRequest);
        await client.PostAsJsonAsync("/api/account/email/confirm", new { user, token }).StatusAsync(HttpStatusCode.NoContent);
        await client.GetAsync("/api/solo/daily/").StatusAsync(HttpStatusCode.OK);
        await client.PostAsync("/api/account/email/resend", null).StatusAsync(HttpStatusCode.BadRequest);
    }

    [SqlServerFact]
    public async Task Unavailable_external_providers_cannot_start_a_login()
    {
        using var providers = new AccountTestProviders(fixture, "player@example.test", enableGoogle: false, enablePendingProviders: true);
        using var client = providers.CreateClient();
        var options = await (await client.GetAsync("/api/account/providers")).JsonAsync();
        Assert.False(options.GetProperty("google").GetBoolean());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, options.GetProperty("googleSignInUrl").ValueKind);
        await client.GetAsync("/api/account/google/start").StatusAsync(HttpStatusCode.NotFound);
        await client.GetAsync("/api/account/google/start?link=true").StatusAsync(HttpStatusCode.NotFound);
        await client.GetAsync("/api/account/google/callback?code=test&state=test").StatusAsync(HttpStatusCode.NotFound);
        await client.PostAsJsonAsync("/api/account/google/complete", new { }).StatusAsync(HttpStatusCode.NotFound);
        await client.PostAsJsonAsync("/api/account/google/link-existing", new { }).StatusAsync(HttpStatusCode.NotFound);
        await client.GetAsync("/api/account/apple/start").StatusAsync(HttpStatusCode.NotFound);
        await client.GetAsync("/api/account/amazon/start").StatusAsync(HttpStatusCode.NotFound);
        await client.RegisterAsync();
    }

    [SqlServerFact]
    public async Task A_confirmed_google_only_account_cannot_request_a_password_reset()
    {
        var subject = Guid.NewGuid().ToString("N");
        var email = $"{subject}@example.test";
        var username = "google_reset_" + subject;
        using var providers = new AccountTestProviders(fixture, email, requireEmail: true);
        using var player = providers.CreateClient();
        await GoogleCallbackAsync(player, subject);
        await player.PostAsJsonAsync("/api/account/google/complete", new { username }).StatusAsync(HttpStatusCode.OK);
        var confirmation = providers.Mail.Confirmation(email);
        await player.PostAsJsonAsync("/api/account/email/confirm", new
        {
            user = confirmation["user"].ToString(),
            token = confirmation["token"].ToString(),
        }).StatusAsync(HttpStatusCode.NoContent);
        using var anonymous = providers.CreateClient();
        await anonymous.PostAsJsonAsync("/api/account/password-recovery/request", new { username }).StatusAsync(HttpStatusCode.NoContent);
        Assert.False(providers.Mail.HasReset(email));
    }

    [SqlServerFact]
    public async Task Google_creates_a_new_account_and_recognizes_it_on_the_next_sign_in()
    {
        var subject = Guid.NewGuid().ToString("N");
        using var providers = new AccountTestProviders(fixture, $"{subject}@example.test");
        using var client = providers.CreateClient();
        var options = await (await client.GetAsync("/api/account/providers")).JsonAsync();
        Assert.True(options.GetProperty("google").GetBoolean());
        client.DefaultRequestHeaders.Host = "elsewhere.example";
        await client.GetAsync("/api/account/google/start").StatusAsync(HttpStatusCode.NotFound);
        await client.PostAsJsonAsync("/api/account/google/complete", new { }).StatusAsync(HttpStatusCode.NotFound);
        await client.PostAsJsonAsync("/api/account/google/link-existing", new { }).StatusAsync(HttpStatusCode.NotFound);
        client.DefaultRequestHeaders.Host = null;
        using var unauthenticatedLink = await client.GetAsync("/api/account/google/start?link=true");
        Assert.Equal("/#google/reauth", unauthenticatedLink.Headers.Location?.OriginalString);

        await client.PostAsJsonAsync("/api/account/google/complete", new { }).StatusAsync(HttpStatusCode.BadRequest);
        await GoogleCallbackAsync(client, subject);
        var choose = await (await client.PostAsJsonAsync("/api/account/google/complete", new { })).JsonAsync();
        Assert.Equal("chooseUsername", choose.GetProperty("status").GetString());
        await client.PostAsJsonAsync("/api/account/google/complete", new { username = "a" }).StatusAsync(HttpStatusCode.BadRequest);
        var unavailable = "taken_" + subject[..12];
        await client.RegisterAsync(unavailable);
        await client.PostAsJsonAsync("/api/account/google/complete", new { username = unavailable })
            .StatusAsync(HttpStatusCode.Conflict);
        var username = "google_" + subject[..12];
        var created = await (await client.PostAsJsonAsync("/api/account/google/complete", new { username })).JsonAsync();
        Assert.Equal("signedIn", created.GetProperty("status").GetString());
        await client.PostAsync("/api/account/logout", null).StatusAsync(HttpStatusCode.NoContent);
        await GoogleCallbackAsync(client, subject);
        var signedIn = await (await client.PostAsJsonAsync("/api/account/google/complete", new { })).JsonAsync();
        Assert.Equal("signedIn", signedIn.GetProperty("status").GetString());
        var player = await (await client.GetAsync("/api/account/session")).JsonAsync();
        Assert.Equal(username, player.GetProperty("username").GetString());
    }

    [SqlServerFact]
    public async Task Google_requires_existing_credentials_for_a_matching_confirmed_email()
    {
        var subject = Guid.NewGuid().ToString("N");
        var username = "existing_" + subject[..12];
        var email = $"{subject}@example.test";
        using var providers = new AccountTestProviders(fixture, email, requireEmail: true);
        using var existing = providers.CreateClient();
        await existing.PostAsJsonAsync("/api/account/register", new { username, email, password = ApiResponses.Password })
            .StatusAsync(HttpStatusCode.OK);
        var confirmation = providers.Mail.Confirmation(email);
        await existing.PostAsJsonAsync("/api/account/email/confirm", new
        {
            user = confirmation["user"].ToString(),
            token = confirmation["token"].ToString(),
        }).StatusAsync(HttpStatusCode.NoContent);

        using var external = providers.CreateClient();
        await GoogleCallbackAsync(external, subject);
        var link = await (await external.PostAsJsonAsync("/api/account/google/complete", new { })).JsonAsync();
        Assert.Equal("linkExisting", link.GetProperty("status").GetString());
        await external.PostAsJsonAsync("/api/account/google/complete", new { username = "another" })
            .StatusAsync(HttpStatusCode.Conflict);
        await external.PostAsJsonAsync("/api/account/google/link-existing", new { username, password = "incorrect-test-password" })
            .StatusAsync(HttpStatusCode.BadRequest);
        var linked = await (await external.PostAsJsonAsync("/api/account/google/link-existing", new { username, password = ApiResponses.Password }))
            .JsonAsync();
        Assert.Equal("signedIn", linked.GetProperty("status").GetString());
        var session = await (await external.GetAsync("/api/account/session")).JsonAsync();
        Assert.Equal(username, session.GetProperty("username").GetString());
    }

    [SqlServerFact]
    public async Task Profile_link_is_idempotent_for_its_owner_and_cannot_be_claimed_by_another_account()
    {
        var subject = Guid.NewGuid().ToString("N");
        using var providers = new AccountTestProviders(fixture, $"{subject}@example.test");
        using var owner = providers.CreateClient();
        using var other = providers.CreateClient();
        await owner.RegisterAsync();
        await other.RegisterAsync();

        for (var attempt = 0; attempt < 2; attempt++)
        {
            await GoogleCallbackAsync(owner, subject, link: true);
            var outcome = await (await owner.PostAsJsonAsync("/api/account/google/complete", new { })).JsonAsync();
            Assert.Equal("linked", outcome.GetProperty("status").GetString());
        }
        await GoogleCallbackAsync(other, subject, link: true);
        await other.PostAsJsonAsync("/api/account/google/complete", new { }).StatusAsync(HttpStatusCode.Conflict);
    }

    [SqlServerFact]
    public async Task Google_only_account_can_be_deleted_after_recent_sign_in_and_recreated()
    {
        var subject = Guid.NewGuid().ToString("N");
        var username = "delete_google_" + subject;
        var signingKey = RandomNumberGenerator.GetBytes(32);
        using var providers = new AccountTestProviders(fixture, subject + "@example.test", signingKey: Convert.ToBase64String(signingKey));
        using var player = providers.CreateClient();
        await GoogleCallbackAsync(player, subject);
        using var completed = await player.PostAsJsonAsync("/api/account/google/complete", new { username });
        Assert.Equal(HttpStatusCode.OK, completed.StatusCode);
        var cookie = Assert.Single(completed.Headers.GetValues("Set-Cookie"), value => value.StartsWith("joelitaire.session=", StringComparison.Ordinal));
        var handler = new JwtSecurityTokenHandler();
        var current = handler.ReadJwtToken(cookie.Split(';')[0]["joelitaire.session=".Length..]);
        var oldIssued = DateTimeOffset.UtcNow.AddMinutes(-11).ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture);
        var oldSession = handler.WriteToken(new JwtSecurityToken(current.Issuer, current.Audiences.Single(),
            current.Claims.Where(claim => claim.Type is JwtRegisteredClaimNames.Sub or PlayerSession.StampClaim)
                .Append(new Claim(JwtRegisteredClaimNames.Iat, oldIssued, ClaimValueTypes.Integer64)),
            expires: DateTime.UtcNow.AddMinutes(40),
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(signingKey), SecurityAlgorithms.HmacSha256)));
        using var stale = providers.CreateClient();
        stale.DefaultRequestHeaders.Add("Cookie", "joelitaire.session=" + oldSession);
        await stale.GetAsync("/api/account/session").StatusAsync(HttpStatusCode.OK);
        await stale.PostAsJsonAsync("/api/account/delete", new { confirmation = "DELETE" }).StatusAsync(HttpStatusCode.Conflict);
        var account = await (await player.GetAsync("/api/account/session")).JsonAsync();
        Assert.False(account.GetProperty("hasPassword").GetBoolean());
        await player.PostAsJsonAsync("/api/account/delete", new { confirmation = "DELETE" }).StatusAsync(HttpStatusCode.NoContent);
        await player.GetAsync("/api/account/session").StatusAsync(HttpStatusCode.Unauthorized);
        await GoogleCallbackAsync(player, subject);
        await player.PostAsJsonAsync("/api/account/google/complete", new { username }).StatusAsync(HttpStatusCode.OK);
        var replacement = await (await player.GetAsync("/api/account/session")).JsonAsync();
        Assert.NotEqual(account.GetProperty("id").GetString(), replacement.GetProperty("id").GetString());
    }

    [SqlServerFact]
    public async Task Registration_quota_is_shared_by_password_and_google_across_ipv6_addresses()
    {
        var subject = Guid.NewGuid().ToString("N");
        using var providers = new AccountTestProviders(fixture, $"{subject}@example.test");
        using var first = providers.CreateClient();
        using var second = providers.CreateClient();
        first.DefaultRequestHeaders.Remove("X-Test-Client-Address");
        second.DefaultRequestHeaders.Remove("X-Test-Client-Address");
        first.DefaultRequestHeaders.Add("X-Test-Client-Address", "2001:db8:abcd:100::1");
        second.DefaultRequestHeaders.Add("X-Test-Client-Address", "2001:db8:abcd:100::2");
        for (var attempt = 0; attempt < 4; attempt++)
            await first.PostAsJsonAsync("/api/account/register", new { username = "x", password = "short" }).StatusAsync(HttpStatusCode.BadRequest);

        await GoogleCallbackAsync(second, subject);
        await second.PostAsJsonAsync("/api/account/google/complete", new { username = "g_" + subject }).StatusAsync(HttpStatusCode.OK);
        using var blocked = await first.PostAsJsonAsync("/api/account/register", new { username = "blocked_" + subject, password = ApiResponses.Password });
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.NotNull(blocked.Headers.RetryAfter);
        first.DefaultRequestHeaders.Add("X-Forwarded-For", "192.0.2.10");
        await first.PostAsJsonAsync("/api/account/register", new { username = "blocked_" + subject, password = ApiResponses.Password }).StatusAsync(HttpStatusCode.TooManyRequests);
        await GoogleCallbackAsync(first, Guid.NewGuid().ToString("N"));
        await first.PostAsJsonAsync("/api/account/google/complete", new { username = "blocked_google_" + subject }).StatusAsync(HttpStatusCode.TooManyRequests);
        await second.PostAsync("/api/account/logout", null).StatusAsync(HttpStatusCode.NoContent);
        await GoogleCallbackAsync(second, subject);
        await second.PostAsJsonAsync("/api/account/google/complete", new { }).StatusAsync(HttpStatusCode.OK);
        using var independent = providers.CreateClient();
        await independent.RegisterAsync();
    }
    private static async Task GoogleCallbackAsync(HttpClient client, string subject, bool link = false)
    {
        using var start = await client.GetAsync(link ? "/api/account/google/start?link=true" : "/api/account/google/start");
        Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
        var location = start.Headers.Location!;
        Assert.Equal("accounts.google.com", location.Host);
        var state = QueryHelpers.ParseQuery(location.Query)["state"].ToString();
        Assert.NotEmpty(state);
        using var callback = await client.GetAsync("/api/account/google/callback?code=" + subject + "&state=" + Uri.EscapeDataString(state));
        Assert.Equal(HttpStatusCode.Redirect, callback.StatusCode);
        Assert.Equal("/#google/complete", callback.Headers.Location?.OriginalString);
    }
}
