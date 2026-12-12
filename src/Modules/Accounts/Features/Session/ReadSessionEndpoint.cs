using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Microsoft.AspNetCore.Identity;

namespace Joelitaire.Modules.Accounts;

internal static class ReadSessionEndpoint
{
    internal static async Task<IResult> HandleAsync(ClaimsPrincipal principal, UserManager<IdentityUser> users, EmailConfirmationSettings settings)
    {
        var user = await users.FindByIdAsync(PlayerSession.UserId(principal));
        return user is null ? Results.Unauthorized() : Results.Ok(await AccountView.ReadAsync(user, users, settings));
    }
}
