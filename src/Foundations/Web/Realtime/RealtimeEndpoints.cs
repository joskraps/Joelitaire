using System.Security.Claims;
using Joelitaire.Foundations.Shared;

namespace Joelitaire.Foundations.Web;

internal static class RealtimeEndpoints
{
    internal static void MapRealtime(this WebApplication app)
    {
        app.MapHub<PlayerHub>("/api/realtime/hub", options => options.CloseOnAuthenticationExpiration = true)
            .RequireAuthorization();
        app.MapGet("/api/realtime/events", (ClaimsPrincipal player, RealtimeStreams streams, CancellationToken cancellation) =>
            TypedResults.ServerSentEvents(streams.Read(player.FindFirstValue(PlayerClaims.Subject)!, cancellation)))
            .RequireAuthorization().ExcludeFromDescription();
    }
}
