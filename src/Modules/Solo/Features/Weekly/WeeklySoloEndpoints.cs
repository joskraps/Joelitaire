using Joelitaire.Modules.Gameplay;
using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Joelitaire.Foundations.Web;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Solo;

internal static class WeeklySoloEndpoints
{
    internal static void MapWeeklySolo(this WebApplication app)
    {
        var routes = app.MapGroup("/api/solo/weekly").RequireAuthorization().RequireAvailability<IGameModeAvailability>(modes => modes.Get(GameMode.WeeklySolo).Playable);
        routes.MapGet("/", OverviewAsync);
        routes.MapPost("/", StartAsync);
        routes.MapGet("/{id:guid}", (Guid id, ClaimsPrincipal player, SoloDb db, TimeProvider time, CancellationToken ct) =>
            ReadGameEndpoint.HandleInModeAsync(id, player, db, time, ct, weekly: true));
        routes.MapPost("/{id:guid}/actions", (Guid id, SoloCommand command, ClaimsPrincipal player, SoloDb db, TimeProvider time, CancellationToken ct) =>
            ExecuteActionEndpoint.HandleInModeAsync(id, command, player, db, time, ct, weekly: true));

        app.MapGet("/api/profile/weekly-solo", HistoryAsync).RequireAuthorization();
    }

    private static async Task<IResult> StartAsync(ClaimsPrincipal player, IMediator mediator, CancellationToken ct)
    {
        try
        {
            var result = await mediator.Send(new StartWeeklyRun(PlayerSession.UserId(player)), ct).ConfigureAwait(false);
            return result.GameId is null ? Results.Conflict("No ranked attempts remain this week.") : Results.Ok(result);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Conflict("Your run changed. Refresh Weekly Solo and try again.");
        }
    }

    private static ValueTask<WeeklyOverview> OverviewAsync(DateOnly? week, int? page, ClaimsPrincipal player,
        IMediator mediator, CancellationToken ct) =>
        mediator.Send(new ReadWeeklyOverview(PlayerSession.UserId(player), week, page ?? 1), ct);

    private static ValueTask<WeeklyHistoryPage> HistoryAsync(int? page, ClaimsPrincipal player,
        IMediator mediator, CancellationToken ct) =>
        mediator.Send(new ReadWeeklyHistory(PlayerSession.UserId(player), page ?? 1), ct);
}
