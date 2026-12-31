using Joelitaire.Modules.Gameplay;
using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Joelitaire.Foundations.Web;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

internal static class CoopEndpoints
{
    internal static void MapPrivateCoop(this WebApplication app)
    {
        MapMode(app, "/api/coop", GameMode.PrivateCoop, competitive: false);
        MapMode(app, "/api/competition", GameMode.SharedBoardCompetition, competitive: true);
        app.MapGet("/api/profile/coop-history", (int? page, ClaimsPrincipal player, RaceDb db, CancellationToken ct) =>
            HistoryAsync(page, player, db, ct, false)).RequireAuthorization();
        app.MapGet("/api/profile/competition-history", (int? page, ClaimsPrincipal player, RaceDb db, CancellationToken ct) =>
            HistoryAsync(page, player, db, ct, true)).RequireAuthorization();
    }

    private static void MapMode(WebApplication app, string path, GameMode mode, bool competitive)
    {
        var routes = app.MapGroup(path).RequireAuthorization().RequireAvailability<IGameModeAvailability>(modes => modes.Get(mode).Playable);
        routes.MapPost("/", async (ClaimsPrincipal player, CoopStore store, CancellationToken ct) =>
            Results.Ok(await store.CreateAsync(PlayerSession.UserId(player), ct, competitive))).RequireRateLimiting(AccountRateLimit.RoomAdmission);
        routes.MapGet("/", (ClaimsPrincipal player, CoopStore store, CancellationToken ct) =>
            store.ActiveAsync(PlayerSession.UserId(player), ct, competitive));
        routes.MapGet("/{id:guid}", (Guid id, ClaimsPrincipal player, CoopStore store, CancellationToken ct) =>
            store.ReadAsync(id, PlayerSession.UserId(player), ct, competitive));
        routes.MapPost("/{id:guid}/join", (Guid id, ClaimsPrincipal player, CoopStore store, CancellationToken ct) =>
            store.JoinAsync(id, PlayerSession.UserId(player), ct, competitive)).RequireRateLimiting(AccountRateLimit.RoomAdmission);
        routes.MapPost("/{id:guid}/presence", (Guid id, ClaimsPrincipal player, CoopStore store, CancellationToken ct) =>
            store.PresenceAsync(id, PlayerSession.UserId(player), ct, competitive));
        routes.MapPost("/{id:guid}/actions", (Guid id, CoopCommand command, ClaimsPrincipal player, CoopStore store, CancellationToken ct) =>
            store.ActAsync(id, PlayerSession.UserId(player), command, ct, competitive));
    }

    private static async Task<IResult> HistoryAsync(int? page, ClaimsPrincipal player, RaceDb db, CancellationToken ct, bool competitive)
    {
        if (page is < 1 or > 1000000) return Results.BadRequest("Choose a valid page.");
        var owner = PlayerSession.UserId(player);
        var rows = await db.CoopRooms.AsNoTracking().Where(room => room.Competitive == competitive && room.CompletedAt != null && room.Status != "cancelled" &&
            (room.HostId == owner || room.GuestId == owner)).OrderByDescending(room => room.CompletedAt).ThenByDescending(room => room.Id)
            .Skip(((page ?? 1) - 1) * 20).Take(21).ToArrayAsync(ct);
        return Results.Ok(new
        {
            Games = rows.Take(20).Select(room => new
            {
                room.Id, room.CompletedAt, Outcome = room.OutcomeFor(owner),
                YourScore = competitive ? room.Score(room.HostId == owner) : (long?)null,
                OpponentScore = competitive ? room.Score(room.HostId != owner) : (long?)null, room.DecidedBy
            }),
            HasMore = rows.Length > 20
        });
    }
}
