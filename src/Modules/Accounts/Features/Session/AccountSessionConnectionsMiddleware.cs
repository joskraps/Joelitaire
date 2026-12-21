using Joelitaire.Foundations.Security;
using Microsoft.AspNetCore.Identity;

namespace Joelitaire.Modules.Accounts;

internal sealed class AccountSessionConnectionsMiddleware(RequestDelegate next, AccountSessionConnections connections)
{
    public async Task InvokeAsync(HttpContext context, UserManager<IdentityUser> users)
    {
        if (context.User.Identity?.IsAuthenticated != true ||
            !context.Request.Path.StartsWithSegments("/api/realtime"))
        {
            await next(context);
            return;
        }

        var player = PlayerSession.UserId(context.User);
        connections.Track(player, context);
        try
        {
            // Recheck after registering so a concurrent reset cannot miss a connecting stream.
            if (!await AccountSessionValidation.IsCurrentAsync(context.User, users, context.RequestAborted))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }
            await next(context);
        }
        finally
        {
            connections.Untrack(player, context);
        }
    }
}
