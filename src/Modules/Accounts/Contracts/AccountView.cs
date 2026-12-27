using Microsoft.AspNetCore.Identity;

namespace Joelitaire.Modules.Accounts;

internal sealed record AccountView(string Id, string Username, string? DisplayName = null, bool HasPassword = true, bool GoogleLinked = false, string? Email = null,
    bool EmailConfirmed = false, bool ConfirmationRequired = false, bool AmazonLinked = false, bool AppleLinked = false,
    bool SupporterPack = false)
{
    internal const string DisplayNameClaim = "joelitaire:display_name";

    internal static async Task<AccountView> ReadAsync(IdentityUser user, UserManager<IdentityUser> users, EmailConfirmationSettings settings)
    {
        var claims = await users.GetClaimsAsync(user);
        var logins = await users.GetLoginsAsync(user);
        return new(user.Id, user.UserName!, claims.FirstOrDefault(claim => claim.Type == DisplayNameClaim)?.Value,
            await users.HasPasswordAsync(user), logins.Any(login => login.LoginProvider == GoogleLoginSettings.Provider),
            user.Email, user.EmailConfirmed, settings.Required, logins.Any(login => login.LoginProvider == AmazonLoginSettings.Provider),
            logins.Any(login => login.LoginProvider == AppleLoginSettings.Provider),
            claims.Any(claim => claim.Type == ReadSupporterPack.ClaimType && claim.Value == ReadSupporterPack.ClaimValue));
    }
}
