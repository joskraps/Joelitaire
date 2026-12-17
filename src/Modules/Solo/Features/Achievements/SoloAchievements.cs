using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Solo;

public sealed class SoloAchievements(SoloDb db)
{
    private enum Criteria { Wins, DrawThree, Timed, Daily, Weekly, Challenges }
    private sealed record Badge(string Id, string Name, string Rule, int Goal, Criteria Criteria, ChallengeKind? Kind = null);
    private sealed record Win(Guid Id, DateTimeOffset? CompletedAt);
    private sealed record ChallengeWin(Guid Id, DateTimeOffset CompletedAt, int Kind);

    private static readonly Badge[] Catalog =
    [
        new("first-win", "First Win", "Win one Single Player deal.", 1, Criteria.Wins),
        new("triple-draw", "Triple Draw", "Win a Draw Three Single Player deal.", 1, Criteria.DrawThree),
        new("beat-the-clock", "Beat the Clock", "Win a timed Single Player deal.", 1, Criteria.Timed),
        new("ten-wins", "Ten Wins", "Win ten Single Player deals.", 10, Criteria.Wins),
        new("fifty-wins", "Fifty Wins", "Win fifty Single Player deals.", 50, Criteria.Wins),
        new("daily-clear", "Daily Clear", "Complete a Daily Solo board.", 1, Criteria.Daily),
        new("weekly-clear", "Weekly Clear", "Complete a Weekly Solo board.", 1, Criteria.Weekly),
        new("first-challenge", "First Challenge", "Clear one Solo Challenge.", 1, Criteria.Challenges),
        new("foundation-builder", "Foundation Builder", "Clear a Foundation Builder challenge.", 1, Criteria.Challenges, ChallengeKind.FoundationBuilder),
        new("one-pass", "One Pass", "Clear a One Pass challenge.", 1, Criteria.Challenges, ChallengeKind.OnePass),
        new("draw-three-challenge", "Draw Three Clear", "Clear a Draw Three challenge.", 1, Criteria.Challenges, ChallengeKind.DrawThreeClear),
        new("tableau-explorer", "Tableau Explorer", "Clear a Tableau Explorer challenge.", 1, Criteria.Challenges, ChallengeKind.TableauExplorer),
        new("balanced-foundations", "Balanced Foundations", "Clear a Balanced Foundations challenge.", 1, Criteria.Challenges, ChallengeKind.BalancedFoundations),
        new("challenge-regular", "Challenge Regular", "Clear five distinct Solo Challenges.", 5, Criteria.Challenges),
        new("challenge-veteran", "Challenge Veteran", "Clear twenty distinct Solo Challenges.", 20, Criteria.Challenges),
    ];

    public async Task<SoloBadgeView[]> ReadAsync(string owner, CancellationToken cancellation)
    {
        var saved = db.BadgeAwards.AsNoTracking().Where(row => row.OwnerId == owner);
        var awards = await saved.ToDictionaryAsync(row => row.BadgeId, cancellation);
        if (Catalog.All(badge => awards.ContainsKey(badge.Id)))
            return Catalog.Select(badge => View(badge, badge.Goal, awards[badge.Id])).ToArray();

        var completed = db.Games.AsNoTracking().Where(game => game.OwnerId == owner &&
            game.Outcome == "won" && !game.TimedOut);
        var wins = completed.InMode(weekly: false, daily: false, challenge: false);
        Task<Win[]> EarliestAsync(IQueryable<SoloRecord> query, int count) =>
            query.OrderBy(game => game.CompletedAt).ThenBy(game => game.Id).Take(count)
                .Select(game => new Win(game.Id, game.CompletedAt)).ToArrayAsync(cancellation);

        var ordinary = await EarliestAsync(wins, 50);
        var drawThree = await EarliestAsync(wins.Where(game => game.DrawCount == 3), 1);
        var timed = await EarliestAsync(wins.Where(game => game.TimerMinutes != null || game.Deadline != null), 1);
        var daily = await EarliestAsync(completed.Where(game => game.RankedPeriodStart != null && game.IsDaily), 1);
        var weekly = await EarliestAsync(completed.Where(game => game.RankedPeriodStart != null && !game.IsDaily), 1);
        var challenges = await ReadChallengeWinsAsync(owner, cancellation);
        var result = new List<SoloBadgeView>(Catalog.Length);
        foreach (var badge in Catalog)
        {
            var eligible = badge.Criteria switch
            {
                Criteria.DrawThree => drawThree,
                Criteria.Timed => timed,
                Criteria.Daily => daily,
                Criteria.Weekly => weekly,
                Criteria.Challenges => challenges.Where(win => badge.Kind is null || win.Kind == (int)badge.Kind)
                    .Select(win => new Win(win.Id, win.CompletedAt)).ToArray(),
                _ => ordinary
            };
            var progress = Math.Min(badge.Goal, eligible.Length);
            if (!awards.TryGetValue(badge.Id, out var earned) && progress == badge.Goal)
            {
                var win = eligible[badge.Goal - 1];
                // The key-range lock serializes inserts for this account and badge, including on replay.
                await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
                    await db.Database.ExecuteSqlInterpolatedAsync($"""
                        INSERT INTO [SoloBadgeAwards] ([OwnerId], [BadgeId], [GameId], [EarnedAt])
                        SELECT {owner}, {badge.Id}, {win.Id}, {win.CompletedAt}
                        WHERE NOT EXISTS (
                            SELECT 1 FROM [SoloBadgeAwards] WITH (UPDLOCK, HOLDLOCK)
                            WHERE [OwnerId] = {owner} AND [BadgeId] = {badge.Id}
                        );
                        """, cancellation));
                earned = await saved.SingleAsync(row => row.BadgeId == badge.Id, cancellation);
            }
            result.Add(View(badge, progress, earned));
        }
        return result.ToArray();
    }

    private Task<List<ChallengeWin>> ReadChallengeWinsAsync(string owner, CancellationToken ct) =>
        db.Database.SqlQuery<ChallengeWin>($"""
            WITH [Attempts] AS (
                SELECT [Id], [CompletedAt], [ChallengeKind] AS [Kind],
                    ROW_NUMBER() OVER (PARTITION BY [ChallengeDay] ORDER BY [CompletedAt], [Id]) AS [Attempt]
                FROM [SoloGames]
                WHERE [OwnerId] = {owner} AND [ChallengeDay] IS NOT NULL AND [ChallengeKind] IS NOT NULL
                    AND [Outcome] = 'won' AND [CompletedAt] IS NOT NULL
            ), [Clears] AS (
                SELECT [Id], [CompletedAt], [Kind],
                    ROW_NUMBER() OVER (ORDER BY [CompletedAt], [Id]) AS [Overall],
                    ROW_NUMBER() OVER (PARTITION BY [Kind] ORDER BY [CompletedAt], [Id]) AS [FirstOfKind]
                FROM [Attempts] WHERE [Attempt] = 1
            )
            SELECT [Id], [CompletedAt], [Kind] FROM [Clears]
            WHERE [Overall] <= 20 OR [FirstOfKind] = 1 ORDER BY [Overall]
            """).ToListAsync(ct);

    private static SoloBadgeView View(Badge badge, int progress, SoloBadgeAward? earned) =>
        new(badge.Id, badge.Name, badge.Rule, badge.Goal, earned is null ? progress : badge.Goal,
            earned?.GameId, earned?.EarnedAt);
}
