using System.Data;
using Joelitaire.Foundations.Web;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

public sealed class SocialRelationshipTransaction(RaceDb db, TimeProvider clock, RealtimePublisher realtime)
{
    internal async Task<SocialOutcome> ChangeAsync(string owner, string friend,
        Func<Friendship?, DateTimeOffset, CancellationToken, Task<SocialOutcome>> apply, CancellationToken ct)
    {
        if (owner == friend || friend.Length > 450) return SocialOutcome.BadRequest("Choose another player.");
        var key = Friendship.Key(owner, friend);
        var result = await db.Database.CreateExecutionStrategy().ExecuteAsync(async cancellation =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellation);
            var link = await db.Friendships.FromSqlInterpolated($"SELECT * FROM [Friendships] WITH (UPDLOCK,HOLDLOCK) WHERE [Id] = {key}")
                .SingleOrDefaultAsync(cancellation);
            var result = await apply(link, clock.GetUtcNow(), cancellation);
            await db.SaveChangesAsync(cancellation);
            await transaction.CommitAsync(cancellation);
            return result;
        }, ct);
        if (result.Succeeded)
        {
            var message = new RealtimeMessage(Guid.NewGuid(), "social.changed", new { });
            await realtime.PublishAsync(owner, message, ct);
            await realtime.PublishAsync(friend, message, ct);
        }
        return result;
    }
}
