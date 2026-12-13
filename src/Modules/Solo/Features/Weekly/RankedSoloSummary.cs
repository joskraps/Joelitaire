using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Solo;

public sealed record RankedSoloResult(long Score, long Rank);
public sealed record RankedSoloModeSummary(RankedSoloResult? Current, RankedSoloResult? AllTime);
public sealed record RankedSoloSummary(RankedSoloModeSummary Daily, RankedSoloModeSummary Weekly);

internal static class RankedSoloSummaryReader
{
    internal static async Task<RankedSoloSummary> ReadAsync(SoloDb db, string owner, DateTimeOffset now, CancellationToken ct)
    {
        var daily = await WeeklyStandings.ReadAsync(db, DailyPeriod.Start(now), owner, 1, ct, daily: true);
        var weekly = await WeeklyStandings.ReadAsync(db, WeeklyPeriod.Start(now), owner, 1, ct);
        var allTime = await db.Database.SqlQuery<AllTimeStanding>($"""
            WITH [Runs] AS (
                SELECT [OwnerId], [IsDaily], [Score],
                    CASE WHEN [IsDaily] = 1 AND [Outcome] = 'won' THEN
                        DATEDIFF_BIG(millisecond, DATEADD(minute, -10, [Deadline]), [CompletedAt]) END AS [Elapsed]
                FROM [SoloGames]
                WHERE [RankedPeriodStart] IS NOT NULL AND [Outcome] IN ('won', 'lost') AND [Score] IS NOT NULL
            ), [BestRuns] AS (
                SELECT [OwnerId], [IsDaily], [Score], [Elapsed],
                    ROW_NUMBER() OVER (PARTITION BY [IsDaily], [OwnerId] ORDER BY [Score] DESC, [Elapsed]) AS [Position]
                FROM [Runs]
            ), [Standings] AS (
                SELECT [OwnerId], [IsDaily], [Score],
                    RANK() OVER (PARTITION BY [IsDaily] ORDER BY [Score] DESC, [Elapsed]) AS [Rank]
                FROM [BestRuns]
                WHERE [Position] = 1
            )
            SELECT [IsDaily], [Score], [Rank]
            FROM [Standings]
            WHERE [OwnerId] = {owner}
            """).ToListAsync(ct);

        RankedSoloModeSummary Summarize(List<WeeklyStanding> standings, bool isDaily)
        {
            var current = standings.SingleOrDefault(standing => standing.OwnerId == owner);
            var best = allTime.SingleOrDefault(standing => standing.IsDaily == isDaily);
            return new(current is null ? null : new(current.Score, current.Rank),
                best is null ? null : new(best.Score, best.Rank));
        }

        return new(Summarize(daily, true), Summarize(weekly, false));
    }

    private sealed record AllTimeStanding(bool IsDaily, long Score, long Rank);
}
