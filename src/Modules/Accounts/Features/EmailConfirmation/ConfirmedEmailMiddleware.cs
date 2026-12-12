using Joelitaire.Foundations.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace Joelitaire.Modules.Accounts;

internal sealed class ConfirmedEmailMiddleware(RequestDelegate next, EmailConfirmationSettings settings)
{
    public async Task InvokeAsync(HttpContext context, UserManager<IdentityUser> users)
    {
        var endpoint = context.GetEndpoint();
        if (settings.Required && context.User.Identity?.IsAuthenticated == true &&
            !context.Request.Path.StartsWithSegments("/api/account") &&
            endpoint?.Metadata.GetMetadata<IAuthorizeData>() is not null &&
            endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null)
        {
            var user = await users.FindByIdAsync(PlayerSession.UserId(context.User));
            if (user?.EmailConfirmed != true)
            {
                await Results.Problem(statusCode: 403, title: "Confirm your email to continue.",
                    type: "urn:joelitaire:email-confirmation-required").ExecuteAsync(context);
                return;
            }
        }

        await next(context);
    }
}
