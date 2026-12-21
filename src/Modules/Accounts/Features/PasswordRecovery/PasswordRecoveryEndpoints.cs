using Joelitaire.Foundations.Security;
using Joelitaire.Foundations.Web;
using Mediator;
using Microsoft.AspNetCore.Routing;

namespace Joelitaire.Modules.Accounts;

internal static class PasswordRecoveryEndpoints
{
    internal static void MapPasswordRecovery(this RouteGroupBuilder account)
    {
        var routes = account.MapGroup("/password-recovery").RequireRateLimiting(AccountRateLimit.PolicyName);
        routes.MapPost("/request", RequestAsync);
        routes.MapPost("/reset", ResetAsync);
    }

    private static async Task<IResult> RequestAsync(PasswordRecoveryInput input, EmailConfirmationSettings settings,
        IMediator mediator, CancellationToken cancellation)
    {
        if (settings.Origin is null)
            return Results.NotFound();

        await mediator.Send(new RequestPasswordRecovery(input.Username?.Trim() ?? "", settings.Origin), cancellation);
        return Results.NoContent();
    }

    private static async Task<IResult> ResetAsync(ResetPassword input, EmailConfirmationSettings settings,
        IMediator mediator, PlayerSession session, AccountSessionConnections connections, HttpContext context,
        CancellationToken cancellation)
    {
        if (!settings.Required)
            return Results.NotFound();

        if (!await mediator.Send(input, cancellation))
            return Results.BadRequest("The password reset link is invalid or expired.");

        connections.Disconnect(input.User!);
        session.End(context);
        return Results.NoContent();
    }
}
