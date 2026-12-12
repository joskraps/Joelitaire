using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Joelitaire.Foundations.Web;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

internal static class JoinRaceRoom
{
    internal static async Task<IResult> HandleAsync(Guid id, ClaimsPrincipal identity, RaceDb db,
        RealtimePublisher realtime, CancellationToken ct)
    {
        var player = PlayerSession.UserId(identity);
        var room = await db.Rooms.SingleOrDefaultAsync(room => room.Id == id && !room.IsRanked, ct);
        if (room is null)
            return Results.NotFound();
        if (room.HasPlayer(player))
            return Results.Ok(RaceRoomView.From(room, player));
        if (room.GuestId is not null)
            return Results.Conflict("This room is full.");
        room.GuestId = player;
        return await RaceLobbyChanges.SaveAsync(room, player, db, realtime, ct);
    }
}
