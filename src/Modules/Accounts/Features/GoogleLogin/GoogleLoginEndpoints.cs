using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Joelitaire.Foundations.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Accounts;

internal static class GoogleLoginEndpoints
{
    internal static void MapGoogleLogin(this RouteGroupBuilder account)
    {
        account.MapGet("/providers", (HttpRequest request, GoogleLoginSettings settings) =>
            Results.Ok(new
            {
                google = settings.IsAvailable(request),
                googleSignInUrl = settings.Origin is { } origin
                    ? new Uri(origin, "/api/account/google/start").AbsoluteUri
                    : null
            }));
        var google = account.MapGroup("/google");
        google.MapGet("/start", StartAsync).RequireRateLimiting(AccountRateLimit.PolicyName);
        google.MapPost("/complete", CompleteAsync).RequireRateLimiting(AccountRateLimit.PolicyName);
        google.MapPost("/link-existing", LinkExistingAsync).RequireRateLimiting(AccountRateLimit.PolicyName);
    }

    private static async Task<IResult> StartAsync(bool? link, HttpContext context, GoogleLoginSettings settings)
    {
        if (!settings.IsAvailable(context.Request))
            return Results.NotFound();

        var properties = new AuthenticationProperties { RedirectUri = GoogleLoginSettings.CompletePage };
        if (link == true)
        {
            if (context.User.Identity?.IsAuthenticated != true || !PlayerSession.IsRecent(context.User, TimeSpan.FromMinutes(10)))
                return Results.Redirect("/#google/reauth");
            properties.Items[GoogleLoginSettings.LinkOwnerKey] = PlayerSession.UserId(context.User);
        }

        await context.SignOutAsync(GoogleLoginSettings.TemporaryScheme);
        return Results.Challenge(properties, [GoogleLoginSettings.Provider]);
    }

    private static async Task<IResult> CompleteAsync(GoogleAccountInput input, HttpContext context,
        GoogleLoginSettings settings, UserManager<IdentityUser> users, AccountDb db, PlayerSession session,
        EmailConfirmationSettings emailSettings, EmailConfirmationSender sender, AbuseAdmission admission)
    {
        if (!settings.IsAvailable(context.Request))
            return Results.NotFound();

        var external = await context.AuthenticateAsync(GoogleLoginSettings.TemporaryScheme);
        var subject = external.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!external.Succeeded || string.IsNullOrWhiteSpace(subject))
            return Results.BadRequest("Google sign-in expired or was canceled. Start again.");

        var verifiedEmail = VerifiedEmail(external.Principal);
        var existing = await users.FindByLoginAsync(GoogleLoginSettings.Provider, subject);
        if (external.Properties?.Items.TryGetValue(GoogleLoginSettings.LinkOwnerKey, out var owner) == true)
        {
            if (context.User.Identity?.IsAuthenticated != true || PlayerSession.UserId(context.User) != owner ||
                !PlayerSession.IsRecent(context.User, TimeSpan.FromMinutes(10)))
                return Results.BadRequest("Sign in again before linking Google.");
            var user = await users.FindByIdAsync(owner!);
            if (user is null || await users.IsLockedOutAsync(user))
                return Results.BadRequest("Could not link Google to this account.");
            if (existing is null && (emailSettings.Required || user.EmailConfirmed) &&
                (!user.EmailConfirmed || verifiedEmail is null || !string.Equals(user.Email, verifiedEmail, StringComparison.OrdinalIgnoreCase)))
                return Results.BadRequest("Confirm a profile email that matches your Google account before linking.");
            if (existing is not null && existing.Id != user.Id)
                return Results.Conflict("This Google account is linked to another player.");
            if (existing is null && !await GoogleAccountLink.AddAsync(users, user, subject))
                return Results.Conflict("Could not link Google. Your profile may already have a Google account linked.");

            session.Refresh(context, user.Id, user.SecurityStamp!);
            await context.SignOutAsync(GoogleLoginSettings.TemporaryScheme);
            return Results.Ok(new { status = "linked" });
        }

        if (existing is null)
        {
            if (verifiedEmail is not null)
            {
                var normalized = users.NormalizeEmail(verifiedEmail);
                if (await users.Users.AnyAsync(user => user.EmailConfirmed && user.NormalizedEmail == normalized,
                    context.RequestAborted))
                    return input.Username is null
                        ? Results.Ok(new { status = "linkExisting" })
                        : Results.Conflict("Link the existing Joelitaire account before continuing.");
            }

            if (input.Username is null)
                return Results.Ok(new { status = "chooseUsername" });
            if (admission.CheckRegistration(context) is { } rejected) return rejected;
            var username = input.Username.Trim();
            if (username.Length is < 3 or > 64)
                return Results.BadRequest("Use a username of 3–64 characters.");
            try
            {
                existing = await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
                {
                    await using var transaction = await db.Database.BeginTransactionAsync(context.RequestAborted);
                    var user = new IdentityUser(username) { Email = verifiedEmail };
                    if (!(await users.CreateAsync(user)).Succeeded ||
                        !(await users.AddLoginAsync(user, GoogleAccountLink.Describe(subject))).Succeeded)
                        return null;
                    await transaction.CommitAsync(context.RequestAborted);
                    return user;
                });
            }
            catch (DbUpdateException)
            {
                return Results.Conflict("That username or Google account is already in use.");
            }
            if (existing is null)
                return Results.Conflict("That username is unavailable or contains unsupported characters.");
            await sender.SendAsync(existing, context.RequestAborted);
        }
        if (await users.IsLockedOutAsync(existing))
            return Results.BadRequest("Could not sign in to this account.");

        await context.SignOutAsync(GoogleLoginSettings.TemporaryScheme);
        session.Start(context, existing.Id, existing.SecurityStamp!);
        return Results.Ok(new { status = "signedIn" });
    }

    private static async Task<IResult> LinkExistingAsync(GoogleLinkInput input, HttpContext context,
        GoogleLoginSettings settings, UserManager<IdentityUser> users, SignInManager<IdentityUser> signIn,
        PlayerSession session)
    {
        if (!settings.IsAvailable(context.Request))
            return Results.NotFound();

        var external = await context.AuthenticateAsync(GoogleLoginSettings.TemporaryScheme);
        var subject = external.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var email = VerifiedEmail(external.Principal);
        if (!external.Succeeded || string.IsNullOrWhiteSpace(subject) || email is null ||
            external.Properties?.Items.ContainsKey(GoogleLoginSettings.LinkOwnerKey) == true)
            return Results.BadRequest("Google sign-in expired or could not be verified. Start again.");

        var username = input.Username?.Trim();
        if (username is null || username.Length is < 3 or > 64 || input.Password is null || input.Password.Length is < 12 or > 128)
            return Results.BadRequest("Enter the username and password for the existing Joelitaire account.");

        var user = await users.FindByNameAsync(username);
        if (user is null || !user.EmailConfirmed ||
            !string.Equals(user.NormalizedEmail, users.NormalizeEmail(email), StringComparison.Ordinal) ||
            !(await signIn.CheckPasswordSignInAsync(user, input.Password, lockoutOnFailure: true)).Succeeded)
            return Results.BadRequest("Could not verify the matching Joelitaire account. Check your username and password.");

        var linked = await users.FindByLoginAsync(GoogleLoginSettings.Provider, subject);
        if (linked?.Id != user.Id && (linked is not null || !await GoogleAccountLink.AddAsync(users, user, subject)))
            return Results.Conflict("Could not link Google. One of these accounts may already be linked.");

        await context.SignOutAsync(GoogleLoginSettings.TemporaryScheme);
        session.Start(context, user.Id, user.SecurityStamp!);
        return Results.Ok(new { status = "signedIn" });
    }

    private static string? VerifiedEmail(ClaimsPrincipal? principal) =>
        bool.TryParse(principal?.FindFirstValue(GoogleLoginSettings.VerifiedEmailClaim), out var verified) &&
        verified && EmailAddress.TryRead(principal?.FindFirstValue(ClaimTypes.Email), out var email) ? email : null;
}
