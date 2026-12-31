using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Accounts;

internal static class SubjectLoginEndpoints
{
    internal static void MapSubjectLogin<TSettings>(this RouteGroupBuilder account, string slug) where TSettings : SubjectLoginSettings
    {
        var provider = account.MapGroup($"/{slug}");
        provider.MapGet("/start", (bool? link, HttpContext context) =>
            StartSignInAsync(context, context.RequestServices.GetRequiredService<TSettings>()))
            .AddEndpointFilter((invocation, next) =>
            {
                if (invocation.GetArgument<bool?>(0) != true) return next(invocation);
                var settings = invocation.HttpContext.RequestServices.GetRequiredService<TSettings>();
                return ValueTask.FromResult<object?>(settings.IsAvailable(invocation.HttpContext.Request)
                    ? Results.Redirect($"/api/account/{slug}/link/start")
                    : Results.NotFound());
            })
            .RequireRateLimiting(AccountRateLimit.PolicyName);
        provider.MapGet("/link/start", (HttpContext context, UserManager<IdentityUser> users, EmailConfirmationSettings emailSettings) =>
            StartLinkAsync(context, context.RequestServices.GetRequiredService<TSettings>(), users, emailSettings))
            .RequireRateLimiting(AccountRateLimit.PolicyName);
        provider.MapPost("/complete", (ExternalAccountInput input, HttpContext context, UserManager<IdentityUser> users, AccountDb db,
            PlayerSession session, EmailConfirmationSettings emailSettings, RegistrationAdmission admission, AppleTokens appleTokens) =>
            CompleteAsync(input, context, context.RequestServices.GetRequiredService<TSettings>(), users, db, session, emailSettings, admission, appleTokens))
            .RequireRateLimiting(AccountRateLimit.PolicyName);
    }

    private static Task<IResult> StartSignInAsync(HttpContext context, SubjectLoginSettings settings) =>
        settings.IsAvailable(context.Request)
            ? ChallengeAsync(context, settings, new AuthenticationProperties { RedirectUri = settings.CompletePageUrl })
            : Task.FromResult(Results.NotFound());

    private static async Task<IResult> StartLinkAsync(HttpContext context, SubjectLoginSettings settings,
        UserManager<IdentityUser> users, EmailConfirmationSettings emailSettings)
    {
        if (!settings.IsAvailable(context.Request)) return Results.NotFound();
        if (context.User.Identity?.IsAuthenticated != true || !PlayerSession.IsRecent(context.User, TimeSpan.FromMinutes(10)))
            return Results.Redirect(settings.ReauthPageUrl);
        var user = await users.FindByIdAsync(PlayerSession.UserId(context.User));
        if (user is null || await users.IsLockedOutAsync(user)) return Results.Unauthorized();
        if (emailSettings.Required && !user.EmailConfirmed) return Results.Redirect("/#profile");
        var properties = new AuthenticationProperties { RedirectUri = settings.CompletePageUrl };
        properties.Items["linkOwner"] = user.Id;
        return await ChallengeAsync(context, settings, properties);
    }

    private static async Task<IResult> ChallengeAsync(HttpContext context, SubjectLoginSettings settings, AuthenticationProperties properties)
    {
        await context.SignOutAsync(settings.Scheme);
        return Results.Challenge(properties, [settings.ProviderName]);
    }

    private static async Task<IResult> CompleteAsync(ExternalAccountInput input, HttpContext context,
        SubjectLoginSettings settings, UserManager<IdentityUser> users, AccountDb db, PlayerSession session,
        EmailConfirmationSettings emailSettings, RegistrationAdmission admission, AppleTokens appleTokens)
    {
        if (!settings.IsAvailable(context.Request)) return Results.NotFound();

        var external = await context.AuthenticateAsync(settings.Scheme);
        var subject = external.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!external.Succeeded || string.IsNullOrWhiteSpace(subject))
            return Results.BadRequest($"{settings.ProviderName} sign-in expired or was canceled. Start again.");

        var existing = await users.FindByLoginAsync(settings.ProviderName, subject);
        if (external.Properties?.Items.TryGetValue("linkOwner", out var owner) == true)
            return await LinkAsync(context, users, db, session, emailSettings, existing, subject, owner!, settings, external, appleTokens);

        var newAccount = existing is null;
        if (existing is null)
        {
            if (input.Username is null) return Results.Ok(new { status = "chooseUsername" });
            if (admission.CheckRegistration(context) is { } rejected) return rejected;
            var username = input.Username.Trim();
            if (username.Length is < 3 or > 64)
                return Results.BadRequest("Use a username of 3–64 characters.");
            try
            {
                existing = await ExternalAccountLink.CreateAsync(users, db, settings.ProviderName,
                    subject, username, email: null, context.RequestAborted,
                    settings is AppleLoginSettings ? user => appleTokens.SaveAsync(users, user, external) : null);
            }
            catch (DbUpdateException)
            {
                return Results.Conflict($"That username or {settings.ProviderName} account is already in use.");
            }
            if (existing is null)
                return Results.Conflict("That username is unavailable or contains unsupported characters.");
        }
        if (await users.IsLockedOutAsync(existing))
            return Results.BadRequest("Could not sign in to this account.");

        if (!newAccount && settings is AppleLoginSettings && !await appleTokens.SaveAsync(users, existing, external))
            return Results.Conflict("Could not save Apple authorization. Try again.");
        await context.SignOutAsync(settings.Scheme);
        session.Start(context, existing.Id, existing.SecurityStamp!);
        return Results.Ok(new { status = "signedIn" });
    }

    private static async Task<IResult> LinkAsync(HttpContext context, UserManager<IdentityUser> users, AccountDb db, PlayerSession session,
        EmailConfirmationSettings emailSettings, IdentityUser? existing, string subject, string owner, SubjectLoginSettings settings, AuthenticateResult external, AppleTokens appleTokens)
    {
        if (context.User.Identity?.IsAuthenticated != true || PlayerSession.UserId(context.User) != owner ||
            !PlayerSession.IsRecent(context.User, TimeSpan.FromMinutes(10)))
            return Results.BadRequest($"Sign in again before linking {settings.ProviderName}.");
        var user = await users.FindByIdAsync(owner);
        if (user is null || await users.IsLockedOutAsync(user))
            return Results.BadRequest($"Could not link {settings.ProviderName} to this account.");
        if (emailSettings.Required && !user.EmailConfirmed)
            return Results.BadRequest($"Confirm your profile email before linking {settings.ProviderName}.");
        if (existing is not null && existing.Id != user.Id)
            return Results.Conflict($"This {settings.ProviderName} account is linked to another player.");
        if (settings is AppleLoginSettings)
        {
            user = await appleTokens.LinkAsync(users, db, owner, subject, external, context.RequestAborted);
            if (user is null)
                return Results.Conflict("Could not link Apple. Your profile may already have an Apple account linked.");
        }
        else if (existing is null && !await ExternalAccountLink.AddAsync(users, user, settings.ProviderName, subject))
            return Results.Conflict($"Could not link {settings.ProviderName}. Your profile may already have a {settings.ProviderName} account linked.");
        session.Refresh(context, user.Id, user.SecurityStamp!);
        await context.SignOutAsync(settings.Scheme);
        return Results.Ok(new { status = "linked" });
    }
}
