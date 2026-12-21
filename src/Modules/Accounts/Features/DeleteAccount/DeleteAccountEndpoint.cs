using Joelitaire.Foundations.Security;
using Joelitaire.Foundations.Web;
using Mediator;
using Microsoft.AspNetCore.Routing;

namespace Joelitaire.Modules.Accounts;

internal static class DeleteAccountEndpoint
{
    internal static void MapDeleteAccount(this RouteGroupBuilder account) =>
        account.MapPost("/delete", HandleAsync).RequireAuthorization().RequireRateLimiting(AccountRateLimit.PolicyName);

    private static async Task<IResult> HandleAsync(DeleteAccountInput input, HttpContext context, IMediator mediator,
        PlayerSession session, AccountSessionConnections connections, CancellationToken cancellation)
    {
        var player = PlayerSession.UserId(context.User);
        var result = await mediator.Send(new DeleteAccount(player, input.Confirmation, input.Password,
            PlayerSession.IsRecent(context.User, TimeSpan.FromMinutes(10))), cancellation);
        if (result.Status != DeleteAccountStatus.Deleted)
            return result.Status switch
            {
                DeleteAccountStatus.InvalidPassword => Results.BadRequest("Check your current password and try again."),
                DeleteAccountStatus.RecentSignInRequired => Results.Conflict("Sign out and sign back in before deleting your account."),
                DeleteAccountStatus.Unauthorized => Results.Unauthorized(),
                _ => Results.Conflict("Could not delete the account. Try again.")
            };

        connections.Disconnect(player);
        foreach (var peer in result.AffectedPlayers ?? [])
            connections.Disconnect(peer);
        session.End(context);
        return Results.NoContent();
    }
}
