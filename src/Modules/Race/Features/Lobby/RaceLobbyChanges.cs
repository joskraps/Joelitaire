using Joelitaire.Foundations.Web;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

internal static class RaceLobbyChanges
{
    internal static async Task<IResult> SaveAsync(RaceRoom room, string player, RaceDb db,
        RealtimePublisher realtime, CancellationToken ct, Action? onCommitted = null)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Conflict("The room changed. Review the current room and try again.");
        }

        onCommitted?.Invoke();
        await realtime.PublishAsync(room.HostId, new(Guid.NewGuid(), "race.lobby", RaceRoomView.From(room, room.HostId)), CancellationToken.None);
        if (room.GuestId is { } guest)
            await realtime.PublishAsync(guest, new(Guid.NewGuid(), "race.lobby", RaceRoomView.From(room, guest)), CancellationToken.None);
        return Results.Ok(RaceRoomView.From(room, player));
    }
}
