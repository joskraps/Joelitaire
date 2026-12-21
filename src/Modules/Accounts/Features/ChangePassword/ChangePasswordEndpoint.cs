using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Microsoft.AspNetCore.Identity;

namespace Joelitaire.Modules.Accounts;

internal static class ChangePasswordEndpoint
{
    internal static async Task<IResult> HandleAsync(ChangePasswordInput input, ClaimsPrincipal principal,
        UserManager<IdentityUser> users, SignInManager<IdentityUser> signIn, PlayerSession session,
        HttpContext context, AccountSessionConnections connections)
    {
        if (input.CurrentPassword is null || input.CurrentPassword.Length is < 12 or > 128 ||
            input.NewPassword is null || input.NewPassword.Length is < 12 or > 128)
            return Results.BadRequest("Enter your current password and a new password of 12–128 characters.");

        var user = await users.FindByIdAsync(PlayerSession.UserId(principal));
        if (user is null)
            return Results.Unauthorized();

        if (!(await signIn.CheckPasswordSignInAsync(user, input.CurrentPassword, lockoutOnFailure: true)).Succeeded)
            return Results.BadRequest("The current password is incorrect or the account is temporarily locked.");

        var result = await users.ChangePasswordAsync(user, input.CurrentPassword, input.NewPassword);
        if (!result.Succeeded)
            return Results.Conflict("Could not change the password. Try again.");

        session.Refresh(context, user.Id, user.SecurityStamp!);
        connections.Disconnect(user.Id);
        return Results.NoContent();
    }
}
