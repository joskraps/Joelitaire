using Joelitaire.Modules.Accounts;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

public sealed class FriendshipStore(RaceDb db, PlayerDirectoryReader players, SocialRelationshipTransaction relationships)
{
    internal async Task<SocialOutcome> SearchAsync(string owner, string? username, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(username) || username.Trim().Length > 256) return SocialOutcome.BadRequest("Enter a username.");
        var player = await players.FindByUsernameAsync(username.Trim(), cancellationToken);
        return player is null || player.Id == owner ? SocialOutcome.NotFound() :
            SocialOutcome.Ok(new { player.Id, player.Username });
    }

    internal async Task<SocialOutcome> RequestAsync(string owner, string friend, CancellationToken ct)
    {
        if (friend.Length > 450) return SocialOutcome.NotFound();
        var target = await players.FindIdAsync(friend, ct);
        if (target is null || owner == target) return SocialOutcome.NotFound();
        friend = target;
        return await relationships.ChangeAsync(owner, friend, async (link, _, cancellation) =>
        {
            if (link is not null)
                return link.Accepted || link.SenderId == owner ? SocialOutcome.NoContent() : SocialOutcome.Conflict("Accept the incoming request.");
            var pending = await db.Friendships.CountAsync(row => row.SenderId == owner && !row.Accepted, cancellation);
            if (pending >= 20) return SocialOutcome.RateLimited();
            db.Friendships.Add(new Friendship { Id = Friendship.Key(owner, friend), SenderId = owner, RecipientId = friend });
            return SocialOutcome.NoContent();
        }, ct);
    }

    internal Task<SocialOutcome> ChangeFriendAsync(string owner, string friend, bool accept, CancellationToken ct) =>
        relationships.ChangeAsync(owner, friend, async (link, _, cancellation) =>
        {
            if (link is null) return SocialOutcome.NotFound();
            if (accept)
            {
                if (link.RecipientId != owner) return SocialOutcome.NotFound();
                link.Accepted = true;
            }
            else
            {
                db.Friendships.Remove(link);
                var pending = await db.GameInvites.Where(row => row.Status == "pending" &&
                    (row.SenderId == owner && row.RecipientId == friend || row.SenderId == friend && row.RecipientId == owner)).ToListAsync(cancellation);
                foreach (var invite in pending) invite.Status = "cancelled";
            }
            return SocialOutcome.NoContent();
        }, ct);
}
