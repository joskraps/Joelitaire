using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Accounts;

public sealed class AppleTokens
{
    internal const string RefreshTokenKey = "appleRefreshToken";
    internal const string HttpClientName = "AppleRevocation";
    private readonly AppleLoginSettings settings;
    private readonly IHttpClientFactory http;
    private readonly ILogger<AppleTokens> logger;
    private readonly IDataProtector protector;

    internal AppleTokens(AppleLoginSettings settings, IDataProtectionProvider dataProtection, IHttpClientFactory http, ILogger<AppleTokens> logger)
    {
        this.settings = settings;
        this.http = http;
        this.logger = logger;
        protector = dataProtection.CreateProtector("Joelitaire.Apple.RefreshToken.v1");
    }

    internal async Task<bool> SaveAsync(UserManager<IdentityUser> users, IdentityUser user, AuthenticateResult external)
    {
        if (external.Properties?.Items.TryGetValue(RefreshTokenKey, out var token) != true || string.IsNullOrEmpty(token))
            return false;
        try
        {
            return (await users.SetAuthenticationTokenAsync(user, AppleLoginSettings.Provider, RefreshTokenKey, protector.CreateProtector(user.Id).Protect(token))).Succeeded;
        }
        catch (DbUpdateException)
        {
            return false;
        }
    }

    internal async Task<IdentityUser?> LinkAsync(UserManager<IdentityUser> users, AccountDb db, string owner,
        string subject, AuthenticateResult external, CancellationToken cancellation)
    {
        return await db.Database.CreateExecutionStrategy().ExecuteAsync<IdentityUser?>(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
            var user = await users.FindByIdAsync(owner);
            if (user is null || await users.IsLockedOutAsync(user)) return null;
            var existing = await users.FindByLoginAsync(AppleLoginSettings.Provider, subject);
            if (existing is not null && existing.Id != user.Id) return null;
            if (existing is null && !await ExternalAccountLink.AddAsync(users, user, AppleLoginSettings.Provider, subject)) return null;
            if (!await SaveAsync(users, user, external)) return null;
            await transaction.CommitAsync(cancellation);
            return user;
        });
    }

    internal async Task RevokeAsync(UserManager<IdentityUser> users, IdentityUser user, CancellationToken cancellation)
    {
        var protectedToken = await users.GetAuthenticationTokenAsync(user, AppleLoginSettings.Provider, RefreshTokenKey);
        if (protectedToken is null) return;
        try
        {
            if (string.IsNullOrWhiteSpace(settings.ClientId) || string.IsNullOrWhiteSpace(settings.PrivateKey))
                throw new InvalidOperationException("Apple credentials are unavailable.");
            using var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = settings.ClientId!,
                ["client_secret"] = AppleClientSecret.Create(settings),
                ["token"] = protector.CreateProtector(user.Id).Unprotect(protectedToken),
                ["token_type_hint"] = "refresh_token",
            });
            using var client = http.CreateClient(HttpClientName);
            using var response = await client.PostAsync(AppleLoginSettings.Issuer + "/auth/revoke", content, cancellation);
            if (response.IsSuccessStatusCode) return;
        }
        catch (Exception error) when (error is CryptographicException or ArgumentException or HttpRequestException or InvalidOperationException ||
            error is OperationCanceledException && !cancellation.IsCancellationRequested)
        {
            // Local deletion must remain available even if provider credentials or connectivity are lost.
        }
        logger.LogWarning("Apple authorization revocation was unavailable during account deletion.");
    }
}
