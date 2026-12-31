using System.Net;
using System.Net.Http.Json;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Joelitaire.Foundations.Security;
using Microsoft.Data.SqlClient;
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
    public async Task Initial_email_assignment_is_atomic_and_immutable_even_before_confirmation()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var username = "email_" + suffix;
        var firstEmail = $"first-{suffix}@example.test";
        var secondEmail = $"second-{suffix}@example.test";
        using var providers = new AccountTestProviders(fixture, firstEmail, requireEmail: true);
        using var first = providers.CreateClient();
        using var second = providers.CreateClient();
        using var observer = providers.CreateClient();
        await first.RegisterAsync(username);
        await second.PostAsJsonAsync("/api/account/login", new { username, password = ApiResponses.Password }).StatusAsync(HttpStatusCode.OK);
        var assignments = await Task.WhenAll(first.PostAsJsonAsync("/api/account/email", new { email = firstEmail }),
            second.PostAsJsonAsync("/api/account/email", new { email = secondEmail }));
        var saved = await Assert.Single(assignments, response => response.StatusCode == HttpStatusCode.OK).JsonAsync();
        var address = saved.GetProperty("account").GetProperty("email").GetString()!;
        var rejected = Assert.Single(assignments, response => response.StatusCode != HttpStatusCode.OK);
        Assert.Contains(rejected.StatusCode, new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Conflict });
        rejected.Dispose();
        await observer.PostAsJsonAsync("/api/account/login", new { username, password = ApiResponses.Password }).StatusAsync(HttpStatusCode.OK);
        var retained = await (await observer.GetAsync("/api/account/session")).JsonAsync();
        Assert.Equal(address, retained.GetProperty("email").GetString());
        Assert.False(retained.GetProperty("emailConfirmed").GetBoolean());
        var same = await (await observer.PostAsJsonAsync("/api/account/email", new { email = address.ToUpperInvariant() })).JsonAsync();
        Assert.False(same.GetProperty("sent").GetBoolean());
        var differentAddress = address == firstEmail ? secondEmail : firstEmail;
        await observer.PostAsJsonAsync("/api/account/email", new { email = differentAddress }).StatusAsync(HttpStatusCode.Conflict);
        var confirmation = providers.Mail.Confirmation(address);
        await observer.PostAsJsonAsync("/api/account/email/confirm", new { user = confirmation["user"].ToString(), token = confirmation["token"].ToString() }).StatusAsync(HttpStatusCode.NoContent);
        await observer.PostAsJsonAsync("/api/account/email", new { email = differentAddress }).StatusAsync(HttpStatusCode.Conflict);
    }
    [SqlServerFact]
    public async Task Unavailable_external_providers_cannot_start_a_login()
    {
        using var providers = new AccountTestProviders(fixture, "player@example.test", enableGoogle: false, enablePendingProviders: true);
        using var client = providers.CreateClient();
        var options = await (await client.GetAsync("/api/account/providers")).JsonAsync();
        Assert.False(options.GetProperty("google").GetBoolean());
        Assert.False(options.GetProperty("amazon").GetBoolean());
        Assert.False(options.GetProperty("apple").GetBoolean());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, options.GetProperty("appleSignInUrl").ValueKind);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, options.GetProperty("amazonSignInUrl").ValueKind);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, options.GetProperty("googleSignInUrl").ValueKind);
        await client.GetAsync("/api/account/google/start").StatusAsync(HttpStatusCode.NotFound);
        await client.GetAsync("/api/account/google/start?link=true").StatusAsync(HttpStatusCode.NotFound);
        await client.GetAsync("/api/account/google/callback?code=test&state=test").StatusAsync(HttpStatusCode.NotFound);
        await client.PostAsJsonAsync("/api/account/google/complete", new { }).StatusAsync(HttpStatusCode.NotFound);
        await client.PostAsJsonAsync("/api/account/google/link-existing", new { }).StatusAsync(HttpStatusCode.NotFound);
        await client.GetAsync("/api/account/apple/start").StatusAsync(HttpStatusCode.NotFound);
        await client.GetAsync("/api/account/apple/link/start").StatusAsync(HttpStatusCode.NotFound);
        await client.GetAsync("/api/account/apple/callback?code=test&state=test").StatusAsync(HttpStatusCode.NotFound);
        await client.PostAsJsonAsync("/api/account/apple/complete", new { }).StatusAsync(HttpStatusCode.NotFound);
        await client.GetAsync("/api/account/amazon/start").StatusAsync(HttpStatusCode.NotFound);
        await client.GetAsync("/api/account/amazon/callback?code=test&state=test").StatusAsync(HttpStatusCode.NotFound);
        await client.PostAsJsonAsync("/api/account/amazon/complete", new { }).StatusAsync(HttpStatusCode.NotFound);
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

    [SqlServerFact]
    public async Task Amazon_registration_requires_its_own_confirmed_email_and_reuses_the_provider_identity()
    {
        var subject = "amzn1.account." + Guid.NewGuid().ToString("N");
        var username = "amazon_" + Guid.NewGuid().ToString("N");
        var email = username + "@example.test";
        using var providers = new AccountTestProviders(fixture, email, requireEmail: true, enableAmazon: true);
        using var player = providers.CreateClient();
        var options = await (await player.GetAsync("/api/account/providers")).JsonAsync();
        Assert.True(options.GetProperty("amazon").GetBoolean());
        Assert.Equal("https://joelitaire.test/api/account/amazon/start", options.GetProperty("amazonSignInUrl").GetString());
        player.DefaultRequestHeaders.Host = "elsewhere.example";
        await player.GetAsync("/api/account/amazon/start").StatusAsync(HttpStatusCode.NotFound);
        await player.GetAsync("/api/account/amazon/callback?code=test&state=test").StatusAsync(HttpStatusCode.NotFound);
        await player.PostAsJsonAsync("/api/account/amazon/complete", new { }).StatusAsync(HttpStatusCode.NotFound);
        player.DefaultRequestHeaders.Host = null;

        var challenge = await AmazonCallbackAsync(player, subject);
        Assert.NotNull(providers.AmazonVerifier);
        Assert.Equal(challenge, WebEncoders.Base64UrlEncode(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(providers.AmazonVerifier!))));
        Assert.Equal("chooseUsername", (await (await player.PostAsJsonAsync("/api/account/amazon/complete", new { })).JsonAsync()).GetProperty("status").GetString());
        await player.PostAsJsonAsync("/api/account/amazon/complete", new { username = "x" }).StatusAsync(HttpStatusCode.BadRequest);
        await player.PostAsJsonAsync("/api/account/amazon/complete", new { username }).StatusAsync(HttpStatusCode.OK);
        var registered = await (await player.GetAsync("/api/account/session")).JsonAsync();
        Assert.True(registered.GetProperty("amazonLinked").GetBoolean());
        Assert.False(registered.GetProperty("googleLinked").GetBoolean());
        Assert.False(registered.GetProperty("hasPassword").GetBoolean());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, registered.GetProperty("email").ValueKind);
        Assert.False(registered.GetProperty("emailConfirmed").GetBoolean());
        await player.GetAsync("/api/solo/daily/").StatusAsync(HttpStatusCode.Forbidden);
        using var restrictedLink = await player.GetAsync("/api/account/amazon/link/start");
        Assert.Equal("/#profile", restrictedLink.Headers.Location?.OriginalString);
        await player.PostAsJsonAsync("/api/account/email", new { email }).StatusAsync(HttpStatusCode.OK);
        var confirmation = providers.Mail.Confirmation(email);
        await player.PostAsJsonAsync("/api/account/email/confirm", new { user = confirmation["user"].ToString(), token = confirmation["token"].ToString() }).StatusAsync(HttpStatusCode.NoContent);
        await player.GetAsync("/api/solo/daily/").StatusAsync(HttpStatusCode.OK);

        await player.PostAsync("/api/account/logout", null).StatusAsync(HttpStatusCode.NoContent);
        await AmazonCallbackAsync(player, subject);
        await player.PostAsJsonAsync("/api/account/amazon/complete", new { username = "ignore-me" }).StatusAsync(HttpStatusCode.OK);
        var restored = await (await player.GetAsync("/api/account/session")).JsonAsync();
        Assert.Equal(registered.GetProperty("id").GetString(), restored.GetProperty("id").GetString());
        Assert.Equal(username, restored.GetProperty("username").GetString());
        await player.PostAsJsonAsync("/api/account/delete", new { confirmation = "DELETE" }).StatusAsync(HttpStatusCode.NoContent);
        await AmazonCallbackAsync(player, subject);
        Assert.Equal("chooseUsername", (await (await player.PostAsJsonAsync("/api/account/amazon/complete", new { })).JsonAsync()).GetProperty("status").GetString());
    }

    [SqlServerFact]
    public async Task Locked_players_cannot_start_a_provider_link_but_can_start_provider_sign_in()
    {
        using var providers = new AccountTestProviders(fixture, "provider@example.test", enableAmazon: true, enableApple: true);
        using var player = providers.CreateClient();
        await player.RegisterAsync();
        var session = await (await player.GetAsync("/api/account/session")).JsonAsync();
        await using var connection = new SqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var update = connection.CreateCommand();
        update.CommandText = """
            UPDATE dbo.AspNetUsers
            SET LockoutEnabled = 1, LockoutEnd = DATEADD(hour, 1, SYSDATETIMEOFFSET())
            WHERE Id = @id
            """;
        update.Parameters.Add("@id", System.Data.SqlDbType.NVarChar, 450).Value = session.GetProperty("id").GetString()!;
        Assert.Equal(1, await update.ExecuteNonQueryAsync());

        foreach (var provider in new[] { "amazon", "apple" })
        {
            var start = $"/api/account/{provider}/start";
            var linkPath = $"/api/account/{provider}/link/start";
            using var legacy = await player.GetAsync(start + "?link=true");
            Assert.Equal(HttpStatusCode.Redirect, legacy.StatusCode);
            Assert.Equal(linkPath, legacy.Headers.Location?.OriginalString);
            await player.GetAsync(linkPath).StatusAsync(HttpStatusCode.Unauthorized);
            using var signIn = await player.GetAsync(start);
            Assert.Equal(HttpStatusCode.Redirect, signIn.StatusCode);
            Assert.True(signIn.Headers.Location?.IsAbsoluteUri);
        }
    }

    [SqlServerFact]
    public async Task Amazon_can_be_linked_alongside_google_and_password_to_the_same_account()
    {
        var subject = "amzn1.account." + Guid.NewGuid().ToString("N");
        var username = "link_" + Guid.NewGuid().ToString("N");
        var otherName = "other_" + Guid.NewGuid().ToString("N");
        var localEmail = $"{username}@example.test";
        var otherEmail = $"{otherName}@example.test";
        using var providers = new AccountTestProviders(fixture, $"google-{username}@example.test", requireEmail: true, enableAmazon: true);
        using var owner = providers.CreateClient();
        using var other = providers.CreateClient();
        await owner.PostAsJsonAsync("/api/account/register", new { username, email = localEmail, password = ApiResponses.Password }).StatusAsync(HttpStatusCode.OK);
        await other.PostAsJsonAsync("/api/account/register", new { username = otherName, email = otherEmail, password = ApiResponses.Password }).StatusAsync(HttpStatusCode.OK);
        var googleSubject = Guid.NewGuid().ToString("N");
        await GoogleCallbackAsync(owner, googleSubject, link: true);
        await owner.PostAsJsonAsync("/api/account/google/complete", new { }).StatusAsync(HttpStatusCode.BadRequest);
        var ownerConfirmation = providers.Mail.Confirmation(localEmail);
        var otherConfirmation = providers.Mail.Confirmation(otherEmail);
        await owner.PostAsJsonAsync("/api/account/email/confirm", new { user = ownerConfirmation["user"].ToString(), token = ownerConfirmation["token"].ToString() }).StatusAsync(HttpStatusCode.NoContent);
        await other.PostAsJsonAsync("/api/account/email/confirm", new { user = otherConfirmation["user"].ToString(), token = otherConfirmation["token"].ToString() }).StatusAsync(HttpStatusCode.NoContent);
        var original = await (await owner.GetAsync("/api/account/session")).JsonAsync();
        await owner.PostAsJsonAsync("/api/account/display-name", new { displayName = "Same account" }).StatusAsync(HttpStatusCode.OK);
        var game = await (await owner.PostAsJsonAsync("/api/solo/", new { drawCount = 1 })).JsonAsync(HttpStatusCode.Created);
        var id = game.GetProperty("id").GetGuid();
        await GoogleCallbackAsync(owner, googleSubject, link: true);
        await owner.PostAsJsonAsync("/api/account/google/complete", new { }).StatusAsync(HttpStatusCode.OK);

        await AmazonCallbackAsync(owner, subject, link: true);
        await owner.PostAsync("/api/account/logout", null).StatusAsync(HttpStatusCode.NoContent);
        await owner.PostAsJsonAsync("/api/account/login", new { username = otherName, password = ApiResponses.Password }).StatusAsync(HttpStatusCode.OK);
        await owner.PostAsJsonAsync("/api/account/amazon/complete", new { }).StatusAsync(HttpStatusCode.BadRequest);
        await owner.PostAsJsonAsync("/api/account/login", new { username, password = ApiResponses.Password }).StatusAsync(HttpStatusCode.OK);
        for (var attempt = 0; attempt < 2; attempt++)
        {
            await AmazonCallbackAsync(owner, subject, link: true);
            Assert.Equal("linked", (await (await owner.PostAsJsonAsync("/api/account/amazon/complete", new { })).JsonAsync()).GetProperty("status").GetString());
        }
        await AmazonCallbackAsync(other, subject, link: true);
        await other.PostAsJsonAsync("/api/account/amazon/complete", new { }).StatusAsync(HttpStatusCode.Conflict);
        await AmazonCallbackAsync(owner, "amzn1.account." + Guid.NewGuid().ToString("N"), link: true);
        await owner.PostAsJsonAsync("/api/account/amazon/complete", new { }).StatusAsync(HttpStatusCode.Conflict);

        await owner.PostAsync("/api/account/logout", null).StatusAsync(HttpStatusCode.NoContent);
        await AmazonCallbackAsync(owner, subject);
        await owner.PostAsJsonAsync("/api/account/amazon/complete", new { }).StatusAsync(HttpStatusCode.OK);
        var linked = await (await owner.GetAsync("/api/account/session")).JsonAsync();
        Assert.Equal(original.GetProperty("id").GetString(), linked.GetProperty("id").GetString());
        Assert.Equal("Same account", linked.GetProperty("displayName").GetString());
        Assert.Equal(localEmail, linked.GetProperty("email").GetString());
        Assert.True(linked.GetProperty("emailConfirmed").GetBoolean());
        Assert.True(linked.GetProperty("googleLinked").GetBoolean());
        Assert.True(linked.GetProperty("amazonLinked").GetBoolean());
        Assert.True(linked.GetProperty("hasPassword").GetBoolean());
        await owner.GetAsync($"/api/solo/{id}").StatusAsync(HttpStatusCode.OK);
    }

    [SqlServerFact]
    public async Task Concurrent_amazon_links_cannot_claim_one_identity_twice_or_attach_two_identities_to_one_player()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var subject = "amzn1.account." + suffix;
        var firstName = "first_" + suffix;
        var secondName = "second_" + suffix;
        using var providers = new AccountTestProviders(fixture, $"{suffix}@example.test", enableAmazon: true);
        using var first = providers.CreateClient();
        using var second = providers.CreateClient();
        using var samePlayer = providers.CreateClient();
        await first.RegisterAsync(firstName);
        await second.RegisterAsync(secondName);
        await AmazonCallbackAsync(first, subject, link: true);
        await AmazonCallbackAsync(second, subject, link: true);
        var claims = await Task.WhenAll(first.PostAsJsonAsync("/api/account/amazon/complete", new { }),
            second.PostAsJsonAsync("/api/account/amazon/complete", new { }));
        Assert.Single(claims, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(claims, response => response.StatusCode == HttpStatusCode.Conflict);
        var loser = claims[0].StatusCode == HttpStatusCode.Conflict ? first : second;
        var loserName = loser == first ? firstName : secondName;
        foreach (var claim in claims) claim.Dispose();
        Assert.False((await (await loser.GetAsync("/api/account/session")).JsonAsync()).GetProperty("amazonLinked").GetBoolean());

        await samePlayer.PostAsJsonAsync("/api/account/login", new { username = loserName, password = ApiResponses.Password }).StatusAsync(HttpStatusCode.OK);
        await AmazonCallbackAsync(loser, subject + "-one", link: true);
        await AmazonCallbackAsync(samePlayer, subject + "-two", link: true);
        var links = await Task.WhenAll(loser.PostAsJsonAsync("/api/account/amazon/complete", new { }),
            samePlayer.PostAsJsonAsync("/api/account/amazon/complete", new { }));
        Assert.Single(links, response => response.StatusCode == HttpStatusCode.OK);
        var rejected = Assert.Single(links, response => response.StatusCode != HttpStatusCode.OK);
        Assert.Contains(rejected.StatusCode, new[] { HttpStatusCode.Conflict, HttpStatusCode.BadRequest });
        var attached = links[0].StatusCode == HttpStatusCode.OK ? subject + "-one" : subject + "-two";
        var unattached = attached == subject + "-one" ? subject + "-two" : subject + "-one";
        foreach (var link in links) link.Dispose();
        using var verify = providers.CreateClient();
        await AmazonCallbackAsync(verify, attached);
        Assert.Equal("signedIn", (await (await verify.PostAsJsonAsync("/api/account/amazon/complete", new { })).JsonAsync()).GetProperty("status").GetString());
        await AmazonCallbackAsync(verify, unattached);
        Assert.Equal("chooseUsername", (await (await verify.PostAsJsonAsync("/api/account/amazon/complete", new { })).JsonAsync()).GetProperty("status").GetString());
    }
    [SqlServerFact]
    public async Task Amazon_rejects_bad_state_audience_and_subject_and_observes_registration_quota()
    {
        using var providers = new AccountTestProviders(fixture, "amazon@example.test", enableAmazon: true);
        using var player = providers.CreateClient();
        using var unauthenticated = await player.GetAsync("/api/account/amazon/link/start");
        Assert.Equal("/#amazon/reauth", unauthenticated.Headers.Location?.OriginalString);
        using var invalid = await player.GetAsync("/api/account/amazon/callback?code=unused&state=bad");
        Assert.Equal("/#amazon/error", invalid.Headers.Location?.OriginalString);
        foreach (var code in new[] { "wrong-audience", "wrong-subject", "missing-subject", "provider-unavailable" })
        {
            await AmazonCallbackAsync(player, code, error: true);
            await player.PostAsJsonAsync("/api/account/amazon/complete", new { username = "bad_amazon" }).StatusAsync(HttpStatusCode.BadRequest);
        }
        for (var attempt = 0; attempt < 5; attempt++)
            await player.PostAsJsonAsync("/api/account/register", new { username = "x", password = "short" }).StatusAsync(HttpStatusCode.BadRequest);
        await AmazonCallbackAsync(player, "amzn1.account." + Guid.NewGuid().ToString("N"));
        await player.PostAsJsonAsync("/api/account/amazon/complete", new { username = "throttled_amazon" }).StatusAsync(HttpStatusCode.TooManyRequests);
    }

    [SqlServerFact]
    public async Task Apple_registration_validates_identity_and_revokes_authorization_on_deletion()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var subject = "apple-" + suffix;
        var username = "apple_" + suffix;
        var email = username + "@example.test";
        using var providers = new AccountTestProviders(fixture, email, requireEmail: true, enableApple: true);
        using var player = providers.CreateClient();
        var options = await (await player.GetAsync("/api/account/providers")).JsonAsync();
        Assert.True(options.GetProperty("apple").GetBoolean());
        Assert.Equal("https://joelitaire.test/api/account/apple/start", options.GetProperty("appleSignInUrl").GetString());
        player.DefaultRequestHeaders.Host = "elsewhere.example";
        await player.GetAsync("/api/account/apple/start").StatusAsync(HttpStatusCode.NotFound);
        await player.GetAsync("/api/account/apple/callback?code=test&state=test").StatusAsync(HttpStatusCode.NotFound);
        await player.PostAsJsonAsync("/api/account/apple/complete", new { }).StatusAsync(HttpStatusCode.NotFound);
        player.DefaultRequestHeaders.Host = null;
        await AppleCallbackAsync(player, subject);
        Assert.Equal("chooseUsername", (await (await player.PostAsJsonAsync("/api/account/apple/complete", new { })).JsonAsync()).GetProperty("status").GetString());
        await player.PostAsJsonAsync("/api/account/apple/complete", new { username }).StatusAsync(HttpStatusCode.OK);
        var registered = await (await player.GetAsync("/api/account/session")).JsonAsync();
        Assert.True(registered.GetProperty("appleLinked").GetBoolean());
        Assert.False(registered.GetProperty("hasPassword").GetBoolean());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, registered.GetProperty("email").ValueKind);
        await player.GetAsync("/api/solo/daily/").StatusAsync(HttpStatusCode.Forbidden);
        using var restricted = await player.GetAsync("/api/account/apple/link/start");
        Assert.Equal("/#profile", restricted.Headers.Location?.OriginalString);
        await player.PostAsJsonAsync("/api/account/email", new { email }).StatusAsync(HttpStatusCode.OK);
        var confirmation = providers.Mail.Confirmation(email);
        await player.PostAsJsonAsync("/api/account/email/confirm", new { user = confirmation["user"].ToString(), token = confirmation["token"].ToString() }).StatusAsync(HttpStatusCode.NoContent);
        await player.PostAsync("/api/account/logout", null).StatusAsync(HttpStatusCode.NoContent);
        await AppleCallbackAsync(player, subject);
        await player.PostAsJsonAsync("/api/account/apple/complete", new { username = "ignore-me" }).StatusAsync(HttpStatusCode.OK);
        var restored = await (await player.GetAsync("/api/account/session")).JsonAsync();
        Assert.Equal(registered.GetProperty("id").GetString(), restored.GetProperty("id").GetString());
        Assert.Equal(email, restored.GetProperty("email").GetString());
        await player.PostAsJsonAsync("/api/account/delete", new { confirmation = "DELETE" }).StatusAsync(HttpStatusCode.NoContent);
        Assert.Equal("refresh-" + subject, providers.AppleRevokedToken);
        await AppleCallbackAsync(player, subject);
        Assert.Equal("chooseUsername", (await (await player.PostAsJsonAsync("/api/account/apple/complete", new { })).JsonAsync()).GetProperty("status").GetString());
    }

    [SqlServerFact]
    public async Task Apple_links_to_existing_account_alongside_google_and_amazon()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var subject = "apple-" + suffix;
        var username = "apple_link_" + suffix;
        var otherName = "other_" + suffix;
        using var providers = new AccountTestProviders(fixture, "provider@example.test", enableApple: true, enableAmazon: true);
        using var owner = providers.CreateClient();
        using var other = providers.CreateClient();
        await owner.RegisterAsync(username);
        await other.RegisterAsync(otherName);
        var original = await (await owner.GetAsync("/api/account/session")).JsonAsync();
        await GoogleCallbackAsync(owner, suffix, link: true);
        await owner.PostAsJsonAsync("/api/account/google/complete", new { }).StatusAsync(HttpStatusCode.OK);
        await AmazonCallbackAsync(owner, suffix, link: true);
        await owner.PostAsJsonAsync("/api/account/amazon/complete", new { }).StatusAsync(HttpStatusCode.OK);
        await AppleCallbackAsync(owner, subject, link: true);
        await owner.PostAsync("/api/account/logout", null).StatusAsync(HttpStatusCode.NoContent);
        await owner.PostAsJsonAsync("/api/account/login", new { username = otherName, password = ApiResponses.Password }).StatusAsync(HttpStatusCode.OK);
        await owner.PostAsJsonAsync("/api/account/apple/complete", new { }).StatusAsync(HttpStatusCode.BadRequest);
        await owner.PostAsJsonAsync("/api/account/login", new { username, password = ApiResponses.Password }).StatusAsync(HttpStatusCode.OK);
        await AppleCallbackAsync(owner, subject, link: true);
        await owner.PostAsJsonAsync("/api/account/apple/complete", new { }).StatusAsync(HttpStatusCode.OK);
        await AppleCallbackAsync(other, subject, link: true);
        await other.PostAsJsonAsync("/api/account/apple/complete", new { }).StatusAsync(HttpStatusCode.Conflict);
        await AppleCallbackAsync(owner, subject + "-other", link: true);
        await owner.PostAsJsonAsync("/api/account/apple/complete", new { }).StatusAsync(HttpStatusCode.Conflict);
        await owner.PostAsync("/api/account/logout", null).StatusAsync(HttpStatusCode.NoContent);
        await AppleCallbackAsync(owner, subject);
        await owner.PostAsJsonAsync("/api/account/apple/complete", new { }).StatusAsync(HttpStatusCode.OK);
        var linked = await (await owner.GetAsync("/api/account/session")).JsonAsync();
        Assert.Equal(original.GetProperty("id").GetString(), linked.GetProperty("id").GetString());
        Assert.True(linked.GetProperty("appleLinked").GetBoolean());
        Assert.True(linked.GetProperty("googleLinked").GetBoolean());
        Assert.True(linked.GetProperty("amazonLinked").GetBoolean());
        Assert.True(linked.GetProperty("hasPassword").GetBoolean());
    }

    [SqlServerFact]
    public async Task Apple_rejects_invalid_tokens_state_and_registration_quota()
    {
        using var providers = new AccountTestProviders(fixture, "apple@example.test", enableApple: true);
        using var player = providers.CreateClient();
        using var unauthenticated = await player.GetAsync("/api/account/apple/link/start");
        Assert.Equal("/#apple/reauth", unauthenticated.Headers.Location?.OriginalString);
        using var invalid = await player.GetAsync("/api/account/apple/callback?code=unused&state=bad");
        Assert.Equal("/#apple/error", invalid.Headers.Location?.OriginalString);
        foreach (var code in new[] { "bad-signature", "bad-issuer", "bad-audience", "bad-nonce", "expired", "missing-subject", "provider-unavailable" })
        {
            await AppleCallbackAsync(player, code, error: true);
            await player.PostAsJsonAsync("/api/account/apple/complete", new { }).StatusAsync(HttpStatusCode.BadRequest);
        }
        using var quota = providers.CreateClient();
        for (var attempt = 0; attempt < 5; attempt++)
            await quota.PostAsJsonAsync("/api/account/register", new { username = "x", password = "short" }).StatusAsync(HttpStatusCode.BadRequest);
        await AppleCallbackAsync(quota, "apple-" + Guid.NewGuid().ToString("N"));
        await quota.PostAsJsonAsync("/api/account/apple/complete", new { username = "throttled_apple" }).StatusAsync(HttpStatusCode.TooManyRequests);
    }

    [SqlServerFact]
    public async Task Apple_revocation_failure_still_allows_local_account_deletion()
    {
        var suffix = Guid.NewGuid().ToString("N");
        using var providers = new AccountTestProviders(fixture, "apple@example.test", enableApple: true);
        using var player = providers.CreateClient();
        await AppleCallbackAsync(player, suffix);
        await player.PostAsJsonAsync("/api/account/apple/complete", new { username = "apple_" + suffix }).StatusAsync(HttpStatusCode.OK);
        providers.AppleRevocationFails = true;
        await player.PostAsJsonAsync("/api/account/delete", new { confirmation = "DELETE" }).StatusAsync(HttpStatusCode.NoContent);
        Assert.Equal("refresh-" + suffix, providers.AppleRevokedToken);
        await player.GetAsync("/api/account/session").StatusAsync(HttpStatusCode.Unauthorized);
    }

    [SqlServerFact]
    public async Task Concurrent_apple_links_cannot_claim_one_identity_twice_or_attach_two_identities_to_one_player()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var subject = "apple-" + suffix;
        var firstName = "first_" + suffix;
        var secondName = "second_" + suffix;
        using var providers = new AccountTestProviders(fixture, $"{suffix}@example.test", enableApple: true);
        using var first = providers.CreateClient();
        using var second = providers.CreateClient();
        using var samePlayer = providers.CreateClient();
        await first.RegisterAsync(firstName);
        await second.RegisterAsync(secondName);
        await AppleCallbackAsync(first, subject, link: true);
        await AppleCallbackAsync(second, subject, link: true);
        var claims = await Task.WhenAll(first.PostAsJsonAsync("/api/account/apple/complete", new { }),
            second.PostAsJsonAsync("/api/account/apple/complete", new { }));
        Assert.Single(claims, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(claims, response => response.StatusCode == HttpStatusCode.Conflict);
        var loser = claims[0].StatusCode == HttpStatusCode.Conflict ? first : second;
        var loserName = loser == first ? firstName : secondName;
        foreach (var claim in claims) claim.Dispose();
        Assert.False((await (await loser.GetAsync("/api/account/session")).JsonAsync()).GetProperty("appleLinked").GetBoolean());

        await samePlayer.PostAsJsonAsync("/api/account/login", new { username = loserName, password = ApiResponses.Password }).StatusAsync(HttpStatusCode.OK);
        await AppleCallbackAsync(loser, subject + "-one", link: true);
        await AppleCallbackAsync(samePlayer, subject + "-two", link: true);
        var links = await Task.WhenAll(loser.PostAsJsonAsync("/api/account/apple/complete", new { }),
            samePlayer.PostAsJsonAsync("/api/account/apple/complete", new { }));
        Assert.Single(links, response => response.StatusCode == HttpStatusCode.OK);
        var rejected = Assert.Single(links, response => response.StatusCode != HttpStatusCode.OK);
        Assert.Contains(rejected.StatusCode, new[] { HttpStatusCode.Conflict, HttpStatusCode.BadRequest });
        var attached = links[0].StatusCode == HttpStatusCode.OK ? subject + "-one" : subject + "-two";
        var unattached = attached == subject + "-one" ? subject + "-two" : subject + "-one";
        foreach (var link in links) link.Dispose();
        using var verify = providers.CreateClient();
        await AppleCallbackAsync(verify, attached);
        Assert.Equal("signedIn", (await (await verify.PostAsJsonAsync("/api/account/apple/complete", new { })).JsonAsync()).GetProperty("status").GetString());
        await AppleCallbackAsync(verify, unattached);
        Assert.Equal("chooseUsername", (await (await verify.PostAsJsonAsync("/api/account/apple/complete", new { })).JsonAsync()).GetProperty("status").GetString());
    }
    [SqlServerFact]
    public async Task Disabled_apple_credentials_do_not_expose_the_provider()
    {
        using var providers = new AccountTestProviders(fixture, "apple@example.test", enableApple: true, disableApple: true);
        using var player = providers.CreateClient();
        var options = await (await player.GetAsync("/api/account/providers")).JsonAsync();
        Assert.False(options.GetProperty("apple").GetBoolean());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, options.GetProperty("appleSignInUrl").ValueKind);
        await player.GetAsync("/api/account/apple/start").StatusAsync(HttpStatusCode.NotFound);
        await player.GetAsync("/api/account/apple/callback?code=test&state=test").StatusAsync(HttpStatusCode.NotFound);
        await player.PostAsJsonAsync("/api/account/apple/complete", new { }).StatusAsync(HttpStatusCode.NotFound);
        await player.RegisterAsync();
    }

    private static async Task AppleCallbackAsync(HttpClient client, string subject, bool link = false, bool error = false)
    {
        using var start = await client.GetAsync(link ? "/api/account/apple/link/start" : "/api/account/apple/start");
        Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
        var location = start.Headers.Location!;
        Assert.Equal("appleid.apple.com", location.Host);
        var query = QueryHelpers.ParseQuery(location.Query);
        Assert.Equal("query", query["response_mode"].ToString());
        Assert.Equal("code", query["response_type"].ToString());
        Assert.Equal("", query["scope"].ToString());
        Assert.Equal("https://joelitaire.test/api/account/apple/callback", query["redirect_uri"].ToString());
        Assert.NotEmpty(query["nonce"].ToString());
        var code = Uri.EscapeDataString(subject + "|" + query["nonce"]);
        using var callback = await client.GetAsync("/api/account/apple/callback?code=" + code + "&state=" + Uri.EscapeDataString(query["state"].ToString()));
        Assert.Equal(HttpStatusCode.Redirect, callback.StatusCode);
        Assert.Equal(error ? "/#apple/error" : "/#apple/complete", callback.Headers.Location?.OriginalString);
    }

    private static async Task<string> AmazonCallbackAsync(HttpClient client, string subject, bool link = false, bool error = false)
    {
        using var start = await client.GetAsync(link ? "/api/account/amazon/link/start" : "/api/account/amazon/start");
        Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
        var location = start.Headers.Location!;
        Assert.Equal("www.amazon.com", location.Host);
        var query = QueryHelpers.ParseQuery(location.Query);
        Assert.Equal("profile:user_id", query["scope"].ToString());
        Assert.Equal("S256", query["code_challenge_method"].ToString());
        Assert.Equal("https://joelitaire.test/api/account/amazon/callback", query["redirect_uri"].ToString());
        var state = query["state"].ToString();
        Assert.NotEmpty(state);
        using var callback = await client.GetAsync("/api/account/amazon/callback?code=" + Uri.EscapeDataString(subject) + "&state=" + Uri.EscapeDataString(state));
        Assert.Equal(HttpStatusCode.Redirect, callback.StatusCode);
        Assert.Equal(error ? "/#amazon/error" : "/#amazon/complete", callback.Headers.Location?.OriginalString);
        return query["code_challenge"].ToString();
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
