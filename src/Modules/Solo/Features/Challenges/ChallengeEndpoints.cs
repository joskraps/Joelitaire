using Joelitaire.Modules.Gameplay;
using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Joelitaire.Foundations.Web;

namespace Joelitaire.Modules.Solo;

internal static class ChallengeEndpoints
{
    internal static void MapSoloChallenges(this WebApplication app)
    {
        var routes = app.MapGroup("/api/solo/challenges").RequireAuthorization().RequireAvailability<IGameModeAvailability>(modes => modes.Get(GameMode.Solo).Playable);
        routes.MapGet("/", (ClaimsPrincipal player, HttpResponse response, ChallengeRuns runs, CancellationToken ct) =>
        {
            response.Headers.CacheControl = "private, no-store";
            return runs.OverviewAsync(PlayerSession.UserId(player), ct);
        });
        routes.MapPost("/", async (ClaimsPrincipal player, ChallengeRuns runs, CancellationToken ct) =>
            new { GameId = await runs.StartAsync(PlayerSession.UserId(player), ct) });
        routes.MapGet("/{id:guid}", (Guid id, ClaimsPrincipal player, SoloDb db, TimeProvider time, CancellationToken ct) =>
            ReadGameEndpoint.HandleInModeAsync(id, player, db, time, ct, weekly: false, challenge: true));
        routes.MapPost("/{id:guid}/actions", (Guid id, SoloCommand command, ClaimsPrincipal player, SoloDb db, TimeProvider time, CancellationToken ct) =>
            ExecuteActionEndpoint.HandleInModeAsync(id, command, player, db, time, ct, weekly: false, challenge: true));
    }
}
