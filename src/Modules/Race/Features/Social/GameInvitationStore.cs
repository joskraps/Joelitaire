using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

internal sealed class GameInvitationStore(RaceDb db, SocialGameModes modes, SocialRelationshipTransaction relationships)
{
    internal Task<IResult> SendInviteAsync(string owner, string friend, string mode, CancellationToken ct) =>
        relationships.ChangeAsync(owner, friend, async (link, now, cancellation) =>
        {
            if (link?.Accepted != true) return Results.NotFound();
            if (!modes.IsPlayable(mode)) return Results.BadRequest("This game mode is unavailable.");
            var existing = await db.GameInvites.AnyAsync(row => row.Mode == mode && row.Status == "pending" && row.ExpiresAt > now &&
                (row.SenderId == owner && row.RecipientId == friend || row.SenderId == friend && row.RecipientId == owner), cancellation);
            if (existing) return Results.Conflict("An invitation is already pending.");
            var recent = await db.GameInvites.CountAsync(row => row.SenderId == owner && row.RecipientId == friend && row.ExpiresAt > now, cancellation);
            if (recent >= 8) return Results.StatusCode(StatusCodes.Status429TooManyRequests);
            var invite = new GameInvite { SenderId = owner, RecipientId = friend, Mode = mode, ExpiresAt = now.AddMinutes(10) };
            db.GameInvites.Add(invite);
            return Results.Ok(new { invite.Id });
        }, ct);

    internal async Task<IResult> RespondAsync(string owner, Guid id, bool accept, CancellationToken ct)
    {
        var existing = await db.GameInvites.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id &&
            (row.SenderId == owner || row.RecipientId == owner), ct);
        if (existing is null) return Results.NotFound();
        var friend = existing.SenderId == owner ? existing.RecipientId : existing.SenderId;
        return await relationships.ChangeAsync(owner, friend, async (link, now, cancellation) =>
        {
            var invite = await db.GameInvites.SingleAsync(row => row.Id == id, cancellation);
            if (accept && invite.RecipientId != owner) return Results.NotFound();
            if (accept && invite.Status == "accepted") return Results.Ok(new { invite.Mode, invite.RoomId });
            if (invite.Status != "pending" || invite.ExpiresAt <= now) return Results.Conflict("Invitation is no longer pending.");
            if (!accept)
            {
                invite.Status = invite.SenderId == owner ? "cancelled" : "declined";
                return Results.NoContent();
            }
            if (link?.Accepted != true || !modes.IsPlayable(invite.Mode)) return Results.Conflict("Invitation is unavailable.");

            if (invite.Mode == "race")
            {
                var room = new RaceRoom { HostId = invite.SenderId, GuestId = invite.RecipientId };
                db.Rooms.Add(room);
                invite.RoomId = room.Id;
            }
            else
            {
                var room = new CoopRoom { HostId = invite.SenderId, GuestId = invite.RecipientId, Competitive = invite.Mode == "competition" };
                db.CoopRooms.Add(room);
                invite.RoomId = room.Id;
            }
            invite.Status = "accepted";
            return Results.Ok(new { invite.Mode, invite.RoomId });
        }, ct);
    }

    internal async Task<IResult> OpenAsync(string owner, Guid id, CancellationToken ct)
    {
        var invite = await db.GameInvites.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id && row.Status == "accepted" &&
            (row.SenderId == owner || row.RecipientId == owner), ct);
        if (invite is null) return Results.NotFound();
        if (invite.SenderId == owner)
            await db.GameInvites.Where(row => row.Id == id).ExecuteUpdateAsync(rows => rows.SetProperty(row => row.SenderSeen, true), ct);
        return Results.Ok(new { invite.Mode, invite.RoomId });
    }
}
