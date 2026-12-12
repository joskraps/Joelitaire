using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Microsoft.AspNetCore.Identity;

namespace Joelitaire.Modules.Accounts;

internal static class UpdateDisplayNameEndpoint
{
    internal static async Task<IResult> HandleAsync(DisplayNameInput input, ClaimsPrincipal principal,
        UserManager<IdentityUser> users, EmailConfirmationSettings settings)
    {
        var name = input.DisplayName?.Trim() ?? "";
        if (name.Length > 64 || name.Any(char.IsControl))
            return Results.BadRequest("Use a display name of up to 64 characters.");

        var user = await users.FindByIdAsync(PlayerSession.UserId(principal));
        if (user is null)
            return Results.Unauthorized();

        var claims = await users.GetClaimsAsync(user);
        var previous = claims.FirstOrDefault(claim => claim.Type == AccountView.DisplayNameClaim);
        if (name == (previous?.Value ?? ""))
            return Results.Ok(await AccountView.ReadAsync(user, users, settings));

        var result = name.Length == 0
            ? await users.RemoveClaimAsync(user, previous!)
            : previous is null
                ? await users.AddClaimAsync(user, new Claim(AccountView.DisplayNameClaim, name))
                : await users.ReplaceClaimAsync(user, previous, new Claim(AccountView.DisplayNameClaim, name));

        return result.Succeeded
            ? Results.Ok(await AccountView.ReadAsync(user, users, settings))
            : Results.Conflict("Could not save the display name. Try again.");
    }
}
