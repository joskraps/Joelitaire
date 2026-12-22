using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace Joelitaire.Integration.Tests;

[Collection(ApiCollection.Name)]
public sealed class PasswordRecoveryTests(ApiFixture fixture)
{
    private const string RequestPath = "/api/account/password-recovery/request";
    private const string ResetPath = "/api/account/password-recovery/reset";
    private const string NewPassword = "new-recovered-password";

    [SqlServerFact]
    public async Task Recovery_is_private_and_requires_a_confirmed_email_and_local_password()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var email = $"{suffix}@example.test";
        var username = $"recovery_{suffix}";
        using var providers = new AccountTestProviders(fixture, email, requireEmail: true);
        using var player = providers.CreateClient();
        using var anonymous = providers.CreateClient();

        await player.PostAsJsonAsync("/api/account/register", new { username, email, password = ApiResponses.Password })
            .StatusAsync(HttpStatusCode.OK);
        await anonymous.PostAsJsonAsync(RequestPath, new { username }).StatusAsync(HttpStatusCode.NoContent);
        Assert.False(providers.Mail.HasReset(email));
        await anonymous.PostAsJsonAsync(RequestPath, new { username = "unknown_" + suffix }).StatusAsync(HttpStatusCode.NoContent);
        using var noEmail = providers.CreateClient();
        var noEmailUsername = "noemail_" + suffix;
        await noEmail.RegisterAsync(noEmailUsername);
        await anonymous.PostAsJsonAsync(RequestPath, new { username = noEmailUsername }).StatusAsync(HttpStatusCode.NoContent);
        await anonymous.PostAsJsonAsync(RequestPath, new { username = "ab" }).StatusAsync(HttpStatusCode.BadRequest);
        await ConfirmAsync(player, providers, email);

        providers.Mail.FailDelivery = true;
        await anonymous.PostAsJsonAsync(RequestPath, new { username }).StatusAsync(HttpStatusCode.NoContent);
        Assert.False(providers.Mail.HasReset(email));
        providers.Mail.FailDelivery = false;
        await anonymous.PostAsJsonAsync(RequestPath, new { username = " " + username + " " }).StatusAsync(HttpStatusCode.NoContent);
        Assert.True(providers.Mail.HasReset(email));

        using var disabled = fixture.CreatePlayerClient();
        await disabled.PostAsJsonAsync(RequestPath, new { username }).StatusAsync(HttpStatusCode.NotFound);
        await disabled.PostAsJsonAsync(ResetPath, new { }).StatusAsync(HttpStatusCode.NotFound);
    }

    [SqlServerFact]
    public async Task Recovery_uses_the_account_rate_limit_and_same_origin_request_header()
    {
        var username = "unknown_" + Guid.NewGuid().ToString("N");
        using var providers = new AccountTestProviders(fixture, "unused@example.test", requireEmail: true);
        using var withoutHeader = providers.CreateClient();
        withoutHeader.DefaultRequestHeaders.Remove("X-Joelitaire-Request");
        await withoutHeader.PostAsJsonAsync(RequestPath, new { username }).StatusAsync(HttpStatusCode.Forbidden);
        using var anonymous = providers.CreateClient();
        for (var attempt = 0; attempt < 20; attempt++)
            await anonymous.PostAsJsonAsync(RequestPath, new { username }).StatusAsync(HttpStatusCode.NoContent);
        await anonymous.PostAsJsonAsync(RequestPath, new { username }).StatusAsync(HttpStatusCode.TooManyRequests);
        using var other = providers.CreateClient();
        await other.PostAsJsonAsync(RequestPath, new { username }).StatusAsync(HttpStatusCode.NoContent);
    }

    [SqlServerFact]
    public async Task Expired_reset_token_cannot_change_the_password()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var email = $"{suffix}@example.test";
        var username = "expired_" + suffix;
        using var providers = new AccountTestProviders(fixture, email, requireEmail: true);
        using var player = providers.CreateClient();
        await player.PostAsJsonAsync("/api/account/register", new { username, email, password = ApiResponses.Password })
            .StatusAsync(HttpStatusCode.OK);
        await ConfirmAsync(player, providers, email);

        using var expired = new AccountTestProviders(fixture, email, requireEmail: true, tokenLifespan: TimeSpan.Zero);
        using var anonymous = expired.CreateClient();
        await anonymous.PostAsJsonAsync(RequestPath, new { username }).StatusAsync(HttpStatusCode.NoContent);
        var link = expired.Mail.Reset(email);
        await anonymous.PostAsJsonAsync(ResetPath, new { user = link["user"].ToString(), token = link["token"].ToString(), newPassword = NewPassword })
            .StatusAsync(HttpStatusCode.BadRequest);
        await anonymous.PostAsJsonAsync("/api/account/login", new { username, password = ApiResponses.Password })
            .StatusAsync(HttpStatusCode.OK);
    }

    [SqlServerFact]
    public async Task Reset_is_single_use_and_revokes_existing_sessions_but_not_other_accounts()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var email = $"{suffix}@example.test";
        var username = $"reset_{suffix}";
        using var providers = new AccountTestProviders(fixture, email, requireEmail: true);
        using var first = providers.CreateClient();
        using var second = providers.CreateClient();
        using var other = providers.CreateClient();
        using var anonymous = providers.CreateClient();
        using var concurrent = providers.CreateClient();

        await first.PostAsJsonAsync("/api/account/register", new { username, email, password = ApiResponses.Password })
            .StatusAsync(HttpStatusCode.OK);
        await ConfirmAsync(first, providers, email);
        await second.PostAsJsonAsync("/api/account/login", new { username, password = ApiResponses.Password })
            .StatusAsync(HttpStatusCode.OK);
        await other.RegisterAsync();
        var otherSession = await (await other.GetAsync("/api/account/session")).JsonAsync();
        for (var attempt = 0; attempt < 5; attempt++)
            await anonymous.PostAsJsonAsync("/api/account/login", new { username, password = "incorrect-recovery-password" })
                .StatusAsync(HttpStatusCode.Unauthorized);
        await anonymous.PostAsJsonAsync("/api/account/login", new { username, password = ApiResponses.Password })
            .StatusAsync(HttpStatusCode.Unauthorized);
        await anonymous.PostAsJsonAsync(RequestPath, new { username }).StatusAsync(HttpStatusCode.NoContent);

        var link = providers.Mail.Reset(email);
        var user = link["user"].ToString();
        var token = link["token"].ToString();
        await anonymous.PostAsJsonAsync(ResetPath, new { user, token, newPassword = "short" }).StatusAsync(HttpStatusCode.BadRequest);
        await anonymous.PostAsJsonAsync(ResetPath, new { user, token = "invalid", newPassword = NewPassword }).StatusAsync(HttpStatusCode.BadRequest);
        await anonymous.PostAsJsonAsync(ResetPath, new { user = otherSession.GetProperty("id").GetString(), token, newPassword = NewPassword })
            .StatusAsync(HttpStatusCode.BadRequest);

        using var stream = await second.GetAsync("/api/realtime/events", HttpCompletionOption.ResponseHeadersRead);
        Assert.Equal(HttpStatusCode.OK, stream.StatusCode);
        using var body = await stream.Content.ReadAsStreamAsync();
        using var reader = new StreamReader(body);
        Assert.NotNull(await reader.ReadLineAsync());

        var resets = await Task.WhenAll(
            anonymous.PostAsJsonAsync(ResetPath, new { user, token, newPassword = NewPassword }),
            concurrent.PostAsJsonAsync(ResetPath, new { user, token, newPassword = NewPassword }));
        try
        {
            Assert.Single(resets, response => response.StatusCode == HttpStatusCode.NoContent);
            Assert.Single(resets, response => response.StatusCode == HttpStatusCode.BadRequest);
        }
        finally
        {
            foreach (var reset in resets) reset.Dispose();
        }

        using var disconnectTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        try
        {
            await reader.ReadToEndAsync(disconnectTimeout.Token);
        }
        catch (IOException) { }
        catch (OperationCanceledException) when (!disconnectTimeout.IsCancellationRequested) { }
        Assert.False(disconnectTimeout.IsCancellationRequested);

        await first.GetAsync("/api/account/session").StatusAsync(HttpStatusCode.Unauthorized);
        await second.GetAsync("/api/account/session").StatusAsync(HttpStatusCode.Unauthorized);
        await second.GetAsync("/api/realtime/events", HttpCompletionOption.ResponseHeadersRead).StatusAsync(HttpStatusCode.Unauthorized);
        await other.GetAsync("/api/account/session").StatusAsync(HttpStatusCode.OK);
        await anonymous.PostAsJsonAsync(ResetPath, new { user, token, newPassword = NewPassword }).StatusAsync(HttpStatusCode.BadRequest);
        await anonymous.PostAsJsonAsync("/api/account/login", new { username, password = ApiResponses.Password }).StatusAsync(HttpStatusCode.Unauthorized);
        await anonymous.PostAsJsonAsync("/api/account/login", new { username, password = NewPassword }).StatusAsync(HttpStatusCode.OK);
    }

    [SqlServerFact]
    public async Task Rejected_email_replacement_preserves_the_session_and_reset_token_but_password_change_invalidates_tokens()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var email = $"{suffix}@example.test";
        var username = $"changed_{suffix}";
        using var providers = new AccountTestProviders(fixture, email, requireEmail: true);
        using var player = providers.CreateClient();
        using var anonymous = providers.CreateClient();
        await player.PostAsJsonAsync("/api/account/register", new { username, email, password = ApiResponses.Password })
            .StatusAsync(HttpStatusCode.OK);
        await ConfirmAsync(player, providers, email);
        await anonymous.PostAsJsonAsync(RequestPath, new { username }).StatusAsync(HttpStatusCode.NoContent);
        var link = providers.Mail.Reset(email);
        var replacement = $"new-{email}";
        await player.PostAsJsonAsync("/api/account/email", new { email = replacement }).StatusAsync(HttpStatusCode.Conflict);
        var retained = await (await player.GetAsync("/api/account/session")).JsonAsync();
        Assert.Equal(email, retained.GetProperty("email").GetString());
        Assert.True(retained.GetProperty("emailConfirmed").GetBoolean());
        await player.GetAsync("/api/account/session").StatusAsync(HttpStatusCode.OK);
        await anonymous.PostAsJsonAsync(ResetPath, new { user = link["user"].ToString(), token = link["token"].ToString(), newPassword = NewPassword })
            .StatusAsync(HttpStatusCode.NoContent);
        await player.GetAsync("/api/account/session").StatusAsync(HttpStatusCode.Unauthorized);
        await player.PostAsJsonAsync("/api/account/login", new { username, password = NewPassword }).StatusAsync(HttpStatusCode.OK);

        await anonymous.PostAsJsonAsync(RequestPath, new { username }).StatusAsync(HttpStatusCode.NoContent);
        var secondLink = providers.Mail.Reset(email);
        await player.PostAsJsonAsync("/api/account/password", new { currentPassword = NewPassword, newPassword = "changed-profile-password" })
            .StatusAsync(HttpStatusCode.NoContent);
        await player.GetAsync("/api/account/session").StatusAsync(HttpStatusCode.OK);
        await anonymous.PostAsJsonAsync(ResetPath, new { user = secondLink["user"].ToString(), token = secondLink["token"].ToString(), newPassword = NewPassword })
            .StatusAsync(HttpStatusCode.BadRequest);
    }

    private static async Task ConfirmAsync(HttpClient player, AccountTestProviders providers, string email)
    {
        var link = providers.Mail.Confirmation(email);
        await player.PostAsJsonAsync("/api/account/email/confirm", new { user = link["user"].ToString(), token = link["token"].ToString() })
            .StatusAsync(HttpStatusCode.NoContent);
    }
}
