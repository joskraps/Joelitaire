using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Accounts;

internal static class GoogleAccountLink
{
    internal static async Task<bool> AddAsync(UserManager<IdentityUser> users, IdentityUser user, string subject)
    {
        if ((await users.GetLoginsAsync(user)).Any(login => login.LoginProvider == GoogleLoginSettings.Provider))
            return false;

        try
        {
            return (await users.AddLoginAsync(user, Describe(subject))).Succeeded;
        }
        catch (DbUpdateException)
        {
            return false;
        }
    }

    internal static UserLoginInfo Describe(string subject) =>
        new(GoogleLoginSettings.Provider, subject, "Google");
}
