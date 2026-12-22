using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Joelitaire.Foundations.Web;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;

namespace Joelitaire.Modules.Accounts;

internal static class AccountEmailEndpoints
{
    internal static void MapAccountEmail(this RouteGroupBuilder routes)
    {
        var email = routes.MapGroup("/email").RequireRateLimiting(AccountRateLimit.PolicyName);
        email.MapPost("/", UpdateAsync).RequireAuthorization();
        email.MapPost("/resend", ResendAsync).RequireAuthorization();
        email.MapPost("/confirm", ConfirmAsync);
    }

    private static async Task<IResult> UpdateAsync(EmailInput input, ClaimsPrincipal principal,
        UserManager<IdentityUser> users, EmailConfirmationSettings settings, EmailConfirmationSender sender,
        CancellationToken ct, PlayerSession session, HttpContext context, AccountSessionConnections connections)
    {
        if (!EmailAddress.TryRead(input.Email, out var address))
            return Results.BadRequest("Enter a valid email address.");

        var user = await users.FindByIdAsync(PlayerSession.UserId(principal));
        if (user is null)
            return Results.Unauthorized();

        var changed = user.Email is null;
        if (!changed && !string.Equals(user.Email, address, StringComparison.OrdinalIgnoreCase))
            return Results.Conflict("Your email address cannot be changed once assigned.");
        if (changed && !(await users.SetEmailAsync(user, address)).Succeeded)
            return Results.Conflict("Could not save that email address.");

        if (changed)
        {
            session.Refresh(context, user.Id, user.SecurityStamp!);
            connections.Disconnect(user.Id);
        }
        var sent = changed && await sender.SendAsync(user, ct);
        return Results.Ok(new { account = await AccountView.ReadAsync(user, users, settings), sent });
    }

    private static async Task<IResult> ResendAsync(ClaimsPrincipal principal, UserManager<IdentityUser> users,
        EmailConfirmationSettings settings, EmailConfirmationSender sender, CancellationToken ct)
    {
        if (!settings.Required)
            return Results.NotFound();
        var user = await users.FindByIdAsync(PlayerSession.UserId(principal));
        if (user is null)
            return Results.Unauthorized();
        if (user.Email is null || user.EmailConfirmed)
            return Results.BadRequest("There is no email awaiting confirmation.");

        return await sender.SendAsync(user, ct) ? Results.NoContent() : Results.StatusCode(503);
    }

    private static async Task<IResult> ConfirmAsync(ConfirmEmailInput input, UserManager<IdentityUser> users,
        EmailConfirmationSettings settings)
    {
        if (!settings.Required)
            return Results.NotFound();
        if (string.IsNullOrWhiteSpace(input.User) || string.IsNullOrWhiteSpace(input.Token) ||
            input.User.Length > 450 || input.Token.Length > 2048)
            return Results.BadRequest("The confirmation link is invalid or expired.");

        var user = await users.FindByIdAsync(input.User);
        return user?.Email is not null && (await users.ConfirmEmailAsync(user, input.Token)).Succeeded
            ? Results.NoContent() : Results.BadRequest("The confirmation link is invalid or expired.");
    }
}
