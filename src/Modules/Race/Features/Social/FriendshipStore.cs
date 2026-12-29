using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

internal sealed class FriendshipStore(RaceDb db, UserManager<IdentityUser> users, SocialRelationshipTransaction relationships)
{
    internal async Task<IResult> SearchAsync(string owner, string? username)
    {
        if (string.IsNullOrWhiteSpace(username) || username.Trim().Length > 256) return Results.BadRequest("Enter a username.");
        var player = await users.FindByNameAsync(username.Trim());
        return player is null || player.Id == owner ? Results.NotFound() :
            Results.Ok(new { player.Id, Username = player.UserName });
    }

    internal async Task<IResult> RequestAsync(string owner, string friend, CancellationToken ct)
    {
        if (friend.Length > 450) return Results.NotFound();
        var target = await users.FindByIdAsync(friend);
        if (target is null || owner == target.Id) return Results.NotFound();
        friend = target.Id;
        return await relationships.ChangeAsync(owner, friend, async (link, _, cancellation) =>
        {
            if (link is not null)
                return link.Accepted || link.SenderId == owner ? Results.NoContent() : Results.Conflict("Accept the incoming request.");
            var pending = await db.Friendships.CountAsync(row => row.SenderId == owner && !row.Accepted, cancellation);
            if (pending >= 20) return Results.StatusCode(StatusCodes.Status429TooManyRequests);
            db.Friendships.Add(new Friendship { Id = Friendship.Key(owner, friend), SenderId = owner, RecipientId = friend });
            return Results.NoContent();
        }, ct);
    }

    internal Task<IResult> ChangeFriendAsync(string owner, string friend, bool accept, CancellationToken ct) =>
        relationships.ChangeAsync(owner, friend, async (link, _, cancellation) =>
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
}
