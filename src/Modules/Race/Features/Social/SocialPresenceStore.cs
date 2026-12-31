using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

public sealed class SocialPresenceStore(RaceDb db, TimeProvider clock)
{
    internal static readonly TimeSpan OnlineWindow = TimeSpan.FromMinutes(1);

    internal async Task<SocialOutcome> PresenceAsync(string owner, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            MERGE [SocialPresence] WITH (HOLDLOCK) AS target
            USING (SELECT {owner} AS [PlayerId], {now} AS [LastSeen]) AS source
            ON target.[PlayerId] = source.[PlayerId]
            WHEN MATCHED AND target.[LastSeen] < source.[LastSeen] THEN UPDATE SET [LastSeen] = source.[LastSeen]
            WHEN NOT MATCHED THEN INSERT ([PlayerId], [LastSeen]) VALUES (source.[PlayerId], source.[LastSeen]);
            """, ct);
        return SocialOutcome.NoContent();
    }
}
