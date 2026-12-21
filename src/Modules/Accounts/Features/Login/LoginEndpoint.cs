using Joelitaire.Foundations.Security;
using Microsoft.AspNetCore.Identity;

namespace Joelitaire.Modules.Accounts;

internal static class LoginEndpoint
{
    internal static async Task<IResult> HandleAsync(Credentials input, UserManager<IdentityUser> users, EmailConfirmationSettings settings,
        SignInManager<IdentityUser> signIn, PlayerSession session, HttpContext context, ILogger<PlayerSession> logger)
    {
        var name = input.Username?.Trim();
        if (name is null || name.Length is < 3 or > 64 || input.Password is null || input.Password.Length is < 12 or > 128)
            return Results.Unauthorized();

        var user = await users.FindByNameAsync(name);
        if (user is null || !(await signIn.CheckPasswordSignInAsync(user, input.Password, lockoutOnFailure: true)).Succeeded)
        {
            logger.LogWarning("Account sign-in rejected.");
            return Results.Unauthorized();
        }

        session.Start(context, user.Id, user.SecurityStamp!);
        return Results.Ok(await AccountView.ReadAsync(user, users, settings));
    }
}
