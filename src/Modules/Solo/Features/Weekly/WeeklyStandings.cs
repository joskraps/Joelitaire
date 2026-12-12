using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Solo;

internal sealed record WeeklyStanding(string OwnerId, long Score, long Rank, bool InPage);

internal static class WeeklyStandings
{
    internal static Task<List<WeeklyStanding>> ReadAsync(SoloDb db, DateTimeOffset week, string owner, int page,
        CancellationToken ct, bool daily = false)
    {
        var offset = (page - 1) * 20;
        if (daily) return ReadDailyAsync(db, week, owner, offset, ct);
        return db.Database.SqlQuery<WeeklyStanding>($"""
            SELECT [OwnerId], [Score], [Rank], CAST(CASE WHEN [Position] > {offset} AND [Position] <= {offset + 20}
                THEN 1 ELSE 0 END AS bit) AS [InPage]
            FROM (
                SELECT [OwnerId], MAX([Score]) AS [Score],
                    RANK() OVER (ORDER BY MAX([Score]) DESC) AS [Rank],
                    ROW_NUMBER() OVER (ORDER BY MAX([Score]) DESC, [OwnerId]) AS [Position]
                FROM [SoloGames]
                WHERE [RankedPeriodStart] = {week} AND [IsDaily] = 0 AND [Outcome] IN ('won', 'lost') AND [Score] IS NOT NULL
                GROUP BY [OwnerId]
            ) AS [Standings]
            WHERE ([Position] > {offset} AND [Position] <= {offset + 20}) OR [OwnerId] = {owner}
            ORDER BY [Position]
            """).ToListAsync(ct);
    }

    private static Task<List<WeeklyStanding>> ReadDailyAsync(SoloDb db, DateTimeOffset day, string owner, int offset,
        CancellationToken ct) => db.Database.SqlQuery<WeeklyStanding>($"""
            SELECT [OwnerId], [Score], [Rank], CAST(CASE WHEN [Position] > {offset} AND [Position] <= {offset + 20}
                THEN 1 ELSE 0 END AS bit) AS [InPage]
            FROM (
                SELECT [OwnerId], [Score], RANK() OVER (ORDER BY [Score] DESC, [Elapsed]) AS [Rank],
                    ROW_NUMBER() OVER (ORDER BY [Score] DESC, [Elapsed], [OwnerId]) AS [Position]
                FROM (
                    SELECT [OwnerId], [Score], CASE WHEN [Outcome] = 'won' THEN
                        DATEDIFF_BIG(millisecond, DATEADD(minute, -10, [Deadline]), [CompletedAt]) END AS [Elapsed]
                    FROM [SoloGames]
                    WHERE [RankedPeriodStart] = {day} AND [IsDaily] = 1 AND [Outcome] IN ('won', 'lost') AND [Score] IS NOT NULL
                ) AS [Runs]
            ) AS [Standings]
            WHERE ([Position] > {offset} AND [Position] <= {offset + 20}) OR [OwnerId] = {owner}
            ORDER BY [Position]
            """).ToListAsync(ct);
}