using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Joelitaire.Foundations.Web;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Solo;

internal static class DailySoloEndpoints
{
    internal static void MapDailySolo(this WebApplication app)
    {
        var daily = app.MapGroup("/api/solo/daily").RequireAuthorization().RequireGameMode(GameMode.DailySolo);
        daily.MapGet("/", (DateOnly? week, int? page, ClaimsPrincipal player, IMediator mediator, CancellationToken ct) =>
            mediator.Send(new ReadWeeklyOverview(PlayerSession.UserId(player), week, page ?? 1, IsDaily: true), ct));
        daily.MapPost("/", StartDailyAsync);
        daily.MapGet("/{id:guid}", (Guid id, ClaimsPrincipal player, SoloDb db, TimeProvider time, CancellationToken ct) =>
            ReadGameEndpoint.HandleInModeAsync(id, player, db, time, ct, weekly: false, daily: true));
        daily.MapPost("/{id:guid}/actions", (Guid id, SoloCommand command, ClaimsPrincipal player, SoloDb db, TimeProvider time, CancellationToken ct) =>
            ExecuteActionEndpoint.HandleInModeAsync(id, command, player, db, time, ct, weekly: false, daily: true));
        app.MapGet("/api/profile/daily-solo", (int? page, ClaimsPrincipal player, IMediator mediator, CancellationToken ct) =>
            mediator.Send(new ReadWeeklyHistory(PlayerSession.UserId(player), page ?? 1, IsDaily: true), ct)).RequireAuthorization();
    }

    private static async Task<IResult> StartDailyAsync(ClaimsPrincipal player, IMediator mediator, CancellationToken ct)
    {
        try
        {
            var result = await mediator.Send(new StartDailyRun(PlayerSession.UserId(player)), ct).ConfigureAwait(false);
            return result.GameId is null ? Results.Conflict("No ranked attempt remains today.") : Results.Ok(result);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Conflict("Your run changed. Refresh Daily Solo and try again.");
        }
    }
}
