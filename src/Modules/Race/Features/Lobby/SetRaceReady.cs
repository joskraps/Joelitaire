using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Joelitaire.Modules.Gameplay;
using Joelitaire.Foundations.Web;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

internal static class SetRaceReady
{
    internal static async Task<IResult> HandleAsync(Guid id, bool ready, ClaimsPrincipal identity, TimeProvider time,
        RaceDb db, RealtimePublisher realtime, CancellationToken ct)
    {
        var player = PlayerSession.UserId(identity);
        var room = await db.Rooms.SingleOrDefaultAsync(room => room.Id == id && !room.IsRanked, ct);
        if (room is null || !room.HasPlayer(player))
            return Results.NotFound();
        if (room.StartsAt is not null)
            return Results.Ok(RaceRoomView.From(room, player));
        if (room.HostId == player)
            room.HostReady = ready;
        else
            room.GuestReady = ready;
        if (room.HostReady && room.GuestReady && room.GuestId is not null && room.StartsAt is null)
            room.Begin(time.GetUtcNow());
        return await RaceLobbyChanges.SaveAsync(room, player, db, realtime, ct,
            room.StartsAt is null ? null : () => GameTelemetry.Started("player_exhibition"));
    }
}
