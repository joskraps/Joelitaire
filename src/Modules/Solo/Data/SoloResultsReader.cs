using Joelitaire.Foundations.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Solo;

public sealed class SoloResultsReader
{
    private readonly SoloDb database;

    internal SoloResultsReader(SoloDb database) => this.database = database;

    public Task<RankedSoloSummary> ReadRankedSummaryAsync(string owner, DateTimeOffset now, CancellationToken ct) =>
        RankedSoloSummaryReader.ReadAsync(database, owner, now, ct);

    public async Task<SoloTotals> ReadTotalsAsync(string owner, CancellationToken cancellation)
    {
        var outcomes = await CompletedGames(owner)
            .GroupBy(game => game.Outcome)
            .Select(group => new { Outcome = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Outcome, group => group.Count, cancellation);
        return new SoloTotals(outcomes.GetValueOrDefault("won"), outcomes.GetValueOrDefault("lost"));
    }

    public async Task<SoloHistoryPage> ReadHistoryAsync(string owner, int offset, int pageSize, CancellationToken cancellation)
    {
        var games = await CompletedGames(owner)
            .OrderByDescending(game => game.CompletedAt)
            .ThenByDescending(game => game.Id)
            .Select(game => new SoloHistoryEntry(game.Id, game.Outcome, game.CompletedAt, game.DrawCount, game.Score, game.TimedOut))
            .ReadPageAsync(offset, pageSize, cancellation);
        return new SoloHistoryPage(games.Items, games.HasMore);
    }

    public async Task<SoloScoreConfiguration[]> ReadTopScoresAsync(string owner, CancellationToken cancellation)
    {
        var scores = await database.Database.SqlQuery<RankedSoloScore>($"""
            SELECT [Id], [Outcome], [CompletedAt], [DrawCount], [Score], [TimedOut], [Timed], [TimerMinutes], [Rank]
            FROM (
                SELECT [Id], [Outcome], [CompletedAt], [DrawCount], [Score], [TimedOut], [TimerMinutes],
                    CAST(CASE WHEN [TimerMinutes] IS NULL AND [Deadline] IS NULL THEN 0 ELSE 1 END AS bit) AS [Timed],
                    ROW_NUMBER() OVER (
                        PARTITION BY [DrawCount], CASE WHEN [TimerMinutes] IS NULL AND [Deadline] IS NULL THEN 0 ELSE 1 END, [TimerMinutes]
                        ORDER BY [Score] DESC, [CompletedAt] DESC, [Id] DESC
                    ) AS [Rank]
                FROM [SoloGames]
                WHERE [OwnerId] = {owner} AND [RankedPeriodStart] IS NULL AND [ChallengeDay] IS NULL AND [IsDaily] = 0
                    AND [Outcome] IN ('won', 'lost') AND [Score] IS NOT NULL
            ) AS [Ranked]
            WHERE [Rank] <= 10
            """).ToListAsync(cancellation);

        return scores.GroupBy(score => new { score.DrawCount, score.Timed, score.TimerMinutes })
            .OrderBy(group => group.Key.DrawCount)
            .ThenBy(group => group.Key.Timed)
            .ThenBy(group => group.Key.TimerMinutes ?? int.MaxValue)
            .Select(group => new SoloScoreConfiguration(group.Key.DrawCount, group.Key.Timed, group.Key.TimerMinutes,
                group.OrderBy(score => score.Rank)
                    .Select(score => new SoloHistoryEntry(score.Id, score.Outcome, score.CompletedAt, score.DrawCount,
                        score.Score, score.TimedOut))
                    .ToArray()))
            .ToArray();
    }

    private IQueryable<SoloRecord> CompletedGames(string owner) => database.Games
        .InMode(weekly: false, daily: false, challenge: false)
        .Where(game => game.OwnerId == owner && (game.Outcome == "won" || game.Outcome == "lost"));
}
