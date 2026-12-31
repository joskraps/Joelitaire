using Joelitaire.Modules.Gameplay;
using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Joelitaire.Foundations.Web;
using Mediator;

namespace Joelitaire.Modules.Race;

internal static class RankedRaceEndpoints
{
    internal static void MapRankedRaces(this WebApplication app)
    {
        var routes = app.MapGroup("/api/race/ranked").RequireAuthorization().RequireAvailability<IGameModeAvailability>(modes => modes.Get(GameMode.RankedRace).Playable);
        routes.MapGet("/queue", (ClaimsPrincipal player, IMediator mediator, CancellationToken ct) =>
            mediator.Send(new ReadRankedQueue(PlayerSession.UserId(player)), ct));
        routes.MapPost("/queue", (RankedQueueInput input, ClaimsPrincipal player, IMediator mediator, CancellationToken ct) =>
            mediator.Send(new ChangeRankedQueue(PlayerSession.UserId(player), input.Action, input.OfferId), ct)).RequireRateLimiting(AccountRateLimit.RankedQueue);
        routes.MapGet("/standings", (DateOnly? week, int? page, ClaimsPrincipal player, IMediator mediator, CancellationToken ct) =>
            mediator.Send(new ReadRankedStandings(PlayerSession.UserId(player), week, page ?? 1), ct));
        routes.MapGroup("/{id:guid}/match").MapPlayerMatch(ranked: true);
        app.MapGet("/api/profile/ranked-races", (int? page, ClaimsPrincipal player, IMediator mediator, CancellationToken ct) =>
            mediator.Send(new ReadRankedHistory(PlayerSession.UserId(player), page ?? 1), ct)).RequireAuthorization();
    }

    private sealed record RankedQueueInput(string Action, Guid? OfferId);
}
