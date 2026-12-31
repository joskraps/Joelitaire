using Joelitaire.Modules.Gameplay;
using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Joelitaire.Foundations.Web;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

internal static class RaceLobbyEndpoints
{
    public static void MapRaceLobby(this WebApplication app)
    {
        var rooms = app.MapGroup("/api/race/rooms").WithTags("Race").RequireAuthorization()
            .RequireAvailability<IGameModeAvailability>(modes => modes.Get(GameMode.SameDealRace).Playable);
        rooms.MapLobbyConnection();
        rooms.MapPost("/", CreateAsync).RequireRateLimiting(AccountRateLimit.RoomAdmission);
        rooms.MapGet("/{id:guid}", ReadAsync);
        rooms.MapPost("/{id:guid}/join", JoinRaceRoom.HandleAsync).RequireRateLimiting(AccountRateLimit.RoomAdmission);
        rooms.MapPut("/{id:guid}/settings", SetRaceSettings.HandleAsync);
        rooms.MapPut("/{id:guid}/ready", SetRaceReady.HandleAsync);
    }

    private static async Task<IResult> CreateAsync(ClaimsPrincipal identity, RaceDb db, CancellationToken ct)
    {
        var room = new RaceRoom { HostId = PlayerSession.UserId(identity) };
        db.Rooms.Add(room);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/race/rooms/{room.Id}", RaceRoomView.From(room, room.HostId));
    }

    private static async Task<IResult> ReadAsync(Guid id, ClaimsPrincipal identity, RaceDb db, CancellationToken ct)
    {
        var player = PlayerSession.UserId(identity);
        var room = await db.Rooms.AsNoTracking().SingleOrDefaultAsync(
            item => item.Id == id && !item.IsRanked && (item.HostId == player || item.GuestId == player), ct);
        return room is not null ? Results.Ok(RaceRoomView.From(room, player)) : Results.NotFound();
    }
}
