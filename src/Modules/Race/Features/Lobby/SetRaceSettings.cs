using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Joelitaire.Foundations.Web;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

internal static class SetRaceSettings
{
    internal static async Task<IResult> HandleAsync(Guid id, RaceSettings settings, ClaimsPrincipal identity,
        RaceDb db, RealtimePublisher realtime, CancellationToken ct)
    {
        var player = PlayerSession.UserId(identity);
        var room = await db.Rooms.SingleOrDefaultAsync(room => room.Id == id && !room.IsRanked, ct);
        if (room is null || !room.HasPlayer(player))
            return Results.NotFound();
        if (room.HostId != player)
            return Results.Forbid();
        if (room.StartsAt is not null)
            return Results.Conflict("The race has already started.");
        if (!settings.IsValid())
            return Results.BadRequest("Choose Draw One or Draw Three and a countdown of 1–30 minutes, or Elapsed Time.");
        if (room.DrawCount == settings.DrawCount && room.CountdownMinutes == settings.CountdownMinutes &&
            room.GuaranteedSolvable == settings.GuaranteedSolvable)
            return Results.Ok(RaceRoomView.From(room, player));
        room.DrawCount = settings.DrawCount;
        room.CountdownMinutes = settings.CountdownMinutes;
        room.GuaranteedSolvable = settings.GuaranteedSolvable;
        room.HostReady = room.GuestReady = false;
        return await RaceLobbyChanges.SaveAsync(room, player, db, realtime, ct);
    }
}
