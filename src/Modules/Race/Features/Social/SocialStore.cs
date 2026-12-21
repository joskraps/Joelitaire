using System.Data;
using Joelitaire.Foundations.Web;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

internal sealed class SocialStore(RaceDb db, UserManager<IdentityUser> users, TimeProvider clock,
    RealtimePublisher realtime, GameModeAvailability modes)
{
    private static readonly Dictionary<string, GameMode> GameModes = new()
    {
        ["coop"] = GameMode.PrivateCoop,
        ["race"] = GameMode.SameDealRace,
        ["competition"] = GameMode.SharedBoardCompetition,
    };

    internal async Task<IResult> SearchAsync(string owner, string? username)
    {
        if (string.IsNullOrWhiteSpace(username) || username.Trim().Length > 256) return Results.BadRequest("Enter a username.");
        var player = await users.FindByNameAsync(username.Trim());
        return player is null || player.Id == owner ? Results.NotFound() :
            Results.Ok(new { player.Id, Username = player.UserName });
    }

    internal async Task<SocialView> ReadAsync(string owner, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var links = await db.Friendships.AsNoTracking().Where(row => row.SenderId == owner || row.RecipientId == owner)
            .ToArrayAsync(ct);
        var recent = now.AddDays(-1);
        var invitations = await db.GameInvites.AsNoTracking().Where(row =>
            (row.SenderId == owner || row.RecipientId == owner) &&
            (row.Status == "pending" && row.ExpiresAt > now || row.Status == "accepted" && row.ExpiresAt > recent))
            .OrderByDescending(row => row.ExpiresAt).Take(100).ToArrayAsync(ct);
        var ids = links.Select(row => row.SenderId == owner ? row.RecipientId : row.SenderId)
            .Concat(invitations.Select(row => row.SenderId == owner ? row.RecipientId : row.SenderId)).Distinct().ToArray();
        var names = await users.Users.Where(user => ids.Contains(user.Id)).ToDictionaryAsync(user => user.Id, user => user.UserName, ct);
        var onlineAfter = now.AddSeconds(-60);
        var online = await db.SocialPresences.AsNoTracking().Where(row => ids.Contains(row.PlayerId) && row.LastSeen > onlineAfter)
            .Select(row => row.PlayerId).ToArrayAsync(ct);
        var friends = links.Select(row =>
        {
            var id = row.SenderId == owner ? row.RecipientId : row.SenderId;
            return new FriendView(id, names.GetValueOrDefault(id) ?? "Player",
                row.Accepted ? "friend" : row.SenderId == owner ? "outgoing" : "incoming", row.Accepted && online.Contains(id));
        }).OrderBy(row => row.Username, StringComparer.OrdinalIgnoreCase).ToArray();
        return new(friends, invitations.Select(row =>
        {
            var incoming = row.RecipientId == owner;
            var id = incoming ? row.SenderId : row.RecipientId;
            return new InvitationView(row.Id, id, names.GetValueOrDefault(id) ?? "Player", row.Mode, row.Status,
                incoming, row.RoomId, row.ExpiresAt, row.SenderSeen);
        }).ToArray(), GameModes.Where(pair => modes.Get(pair.Value).Playable).Select(pair => pair.Key).ToArray());
    }

    internal async Task<IResult> PresenceAsync(string owner, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            MERGE [SocialPresence] WITH (HOLDLOCK) AS target
            USING (SELECT {owner} AS [PlayerId], {now} AS [LastSeen]) AS source
            ON target.[PlayerId] = source.[PlayerId]
            WHEN MATCHED AND target.[LastSeen] < source.[LastSeen] THEN UPDATE SET [LastSeen] = source.[LastSeen]
            WHEN NOT MATCHED THEN INSERT ([PlayerId], [LastSeen]) VALUES (source.[PlayerId], source.[LastSeen]);
            """, ct);
        return Results.NoContent();
    }

    internal async Task<IResult> RequestAsync(string owner, string friend, CancellationToken ct)
    {
        if (friend.Length > 450) return Results.NotFound();
        var target = await users.FindByIdAsync(friend);
        if (target is null || owner == target.Id) return Results.NotFound();
        friend = target.Id;
        return await ChangeAsync(owner, friend, async (link, _) =>
        {
            if (link is not null)
                return link.Accepted || link.SenderId == owner ? Results.NoContent() : Results.Conflict("Accept the incoming request.");
            var pending = await db.Friendships.CountAsync(row => row.SenderId == owner && !row.Accepted, ct);
            if (pending >= 20) return Results.StatusCode(StatusCodes.Status429TooManyRequests);
            db.Friendships.Add(new Friendship { Id = Friendship.Key(owner, friend), SenderId = owner, RecipientId = friend });
            return Results.NoContent();
        }, ct);
    }
    internal Task<IResult> ChangeFriendAsync(string owner, string friend, bool accept, CancellationToken ct) =>
        ChangeAsync(owner, friend, async (link, _) =>
        {
            if (link is null) return Results.NotFound();
            if (accept)
            {
                if (link.RecipientId != owner) return Results.NotFound();
                link.Accepted = true;
            }
            else
            {
                db.Friendships.Remove(link);
                var pending = await db.GameInvites.Where(row => row.Status == "pending" &&
                    (row.SenderId == owner && row.RecipientId == friend || row.SenderId == friend && row.RecipientId == owner)).ToListAsync(ct);
                foreach (var invite in pending) invite.Status = "cancelled";
            }
            return Results.NoContent();
        }, ct);

    internal Task<IResult> SendInviteAsync(string owner, string friend, string mode, CancellationToken ct) =>
        ChangeAsync(owner, friend, async (link, now) =>
        {
            if (link?.Accepted != true) return Results.NotFound();
            if (!Playable(mode)) return Results.BadRequest("This game mode is unavailable.");
            var existing = await db.GameInvites.AnyAsync(row => row.Mode == mode && row.Status == "pending" && row.ExpiresAt > now &&
                (row.SenderId == owner && row.RecipientId == friend || row.SenderId == friend && row.RecipientId == owner), ct);
            if (existing) return Results.Conflict("An invitation is already pending.");
            var recent = await db.GameInvites.CountAsync(row => row.SenderId == owner && row.RecipientId == friend && row.ExpiresAt > now, ct);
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
        return await ChangeAsync(owner, friend, async (link, now) =>
        {
            var invite = await db.GameInvites.SingleAsync(row => row.Id == id, ct);
            if (accept && invite.RecipientId != owner) return Results.NotFound();
            if (accept && invite.Status == "accepted") return Results.Ok(new { invite.Mode, invite.RoomId });
            if (invite.Status != "pending" || invite.ExpiresAt <= now) return Results.Conflict("Invitation is no longer pending.");
            if (!accept)
            {
                invite.Status = invite.SenderId == owner ? "cancelled" : "declined";
                return Results.NoContent();
            }
            if (link?.Accepted != true || !Playable(invite.Mode)) return Results.Conflict("Invitation is unavailable.");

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

    private bool Playable(string mode) => GameModes.TryGetValue(mode, out var flag) && modes.Get(flag).Playable;

    private async Task<IResult> ChangeAsync(string owner, string friend,
        Func<Friendship?, DateTimeOffset, Task<IResult>> apply, CancellationToken ct)
    {
        if (owner == friend || friend.Length > 450) return Results.BadRequest("Choose another player.");
        var key = Friendship.Key(owner, friend);
        var result = await db.Database.CreateExecutionStrategy().ExecuteAsync(async cancellation =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellation);
            var link = await db.Friendships.FromSqlInterpolated($"SELECT * FROM [Friendships] WITH (UPDLOCK,HOLDLOCK) WHERE [Id] = {key}")
                .SingleOrDefaultAsync(cancellation);
            var result = await apply(link, clock.GetUtcNow());
            await db.SaveChangesAsync(cancellation);
            await transaction.CommitAsync(cancellation);
            return result;
        }, ct);
        if (result is IStatusCodeHttpResult { StatusCode: >= 200 and < 300 })
        {
            var message = new RealtimeMessage(Guid.NewGuid(), "social.changed", new { });
            await realtime.PublishAsync(owner, message, ct);
            await realtime.PublishAsync(friend, message, ct);
        }
        return result;
    }
}
