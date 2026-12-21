using Joelitaire.Foundations.Security;
using Joelitaire.Foundations.Web;
using Microsoft.AspNetCore.Identity;

namespace Joelitaire.Modules.Accounts;

internal static class RegisterEndpoint
{
    internal static async Task<IResult> HandleAsync(RegisterInput input, UserManager<IdentityUser> users,
        PlayerSession session, HttpContext context, EmailConfirmationSettings settings, EmailConfirmationSender sender, AbuseAdmission admission)
    {
        if (admission.CheckRegistration(context) is { } rejected) return rejected;
        var name = input.Username?.Trim();
        if (name is null || name.Length is < 3 or > 64 || input.Password is null || input.Password.Length is < 12 or > 128)
            return Results.BadRequest("Use a username of 3–64 characters and a password of 12–128 characters.");

        string? email = null;
        if (!string.IsNullOrWhiteSpace(input.Email) && !EmailAddress.TryRead(input.Email, out email))
            return Results.BadRequest("Enter a valid email address.");

        var user = new IdentityUser(name) { Email = email };
        var result = await users.CreateAsync(user, input.Password);
        if (!result.Succeeded)
            return Results.BadRequest("That username is unavailable or contains unsupported characters.");

        session.Start(context, user.Id, user.SecurityStamp!);
        await sender.SendAsync(user, context.RequestAborted);
        return Results.Ok(await AccountView.ReadAsync(user, users, settings));
    }
}
