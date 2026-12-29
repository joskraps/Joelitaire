using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

internal sealed class SocialOverviewReader(RaceDb db, UserManager<IdentityUser> users, TimeProvider clock,
    SocialGameModes modes)
{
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
        var onlineAfter = now - SocialPresenceStore.OnlineWindow;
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
        }).ToArray(), modes.PlayableModes());
    }
}
