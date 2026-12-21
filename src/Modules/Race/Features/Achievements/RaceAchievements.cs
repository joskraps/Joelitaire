using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

public sealed class RaceAchievements(RaceDb db)
{
    private sealed record Badge(string Id, string Name, string Rule);
    private sealed record Earned(string BadgeId, Guid Id, DateTimeOffset CompletedAt);

    private static readonly Badge[] Catalog =
    [
        new("bot-race-win", "Bot Race Win", "Win a Bot Exhibition race."),
        new("bot-race-clear", "Bot Race Clear", "Complete all four foundations in a Bot Exhibition race."),
        new("player-race-win", "Player Race Win", "Win a Player Exhibition race."),
        new("player-race-clear", "Player Race Clear", "Complete all four foundations in a Player Exhibition race."),
        new("ranked-race-win", "Ranked Race Win", "Win a Ranked Race."),
        new("ranked-race-clear", "Ranked Race Clear", "Complete all four foundations in a Ranked Race."),
    ];

    public async Task<RaceBadgeView[]> ReadAsync(string owner, CancellationToken ct)
    {
        var earned = await db.Database.SqlQuery<Earned>($"""
            WITH [Settled] AS (
                SELECT [Id], [CompletedAt], 'bot-race' AS [Mode], 'player' AS [Seat], [Winner], [PlayerStatus] AS [Status]
                FROM [BotMatches]
                WHERE [OwnerId] = {owner} AND [CompletedAt] IS NOT NULL AND [Winner] IN ('player', 'bot', 'draw')
                UNION ALL
                SELECT [Id], [CompletedAt], CASE WHEN [IsRanked] = 1 THEN 'ranked-race' ELSE 'player-race' END,
                    CASE WHEN [HostId] = {owner} THEN 'host' ELSE 'guest' END,
                    CASE WHEN [IsRanked] = 1 THEN [RankedWinner] ELSE JSON_VALUE([Snapshot], '$.Winner') END,
                    CASE WHEN [HostId] = {owner} THEN JSON_VALUE([Snapshot], '$.Host.Status')
                         ELSE JSON_VALUE([Snapshot], '$.Guest.Status') END
                FROM [RaceRooms]
                CROSS APPLY (VALUES (CASE WHEN ISJSON([MatchState]) = 1 THEN [MatchState] END)) AS [State]([Snapshot])
                WHERE [CompletedAt] IS NOT NULL AND ([HostId] = {owner} OR [GuestId] = {owner})
            ), [Qualified] AS (
                SELECT [Id], [CompletedAt], CONCAT([Mode], [Suffix]) AS [BadgeId],
                    ROW_NUMBER() OVER (PARTITION BY [Mode], [Suffix] ORDER BY [CompletedAt], [Id]) AS [Position]
                FROM [Settled]
                CROSS APPLY (VALUES ('-win', CASE WHEN [Winner] = [Seat] THEN 1 ELSE 0 END),
                                    ('-clear', CASE WHEN [Status] = 'completed' THEN 1 ELSE 0 END)) AS [Badge]([Suffix], [Eligible])
                WHERE [Winner] IN ('player', 'bot', 'host', 'guest', 'draw') AND [Eligible] = 1
            )
            SELECT [BadgeId], [Id], [CompletedAt] FROM [Qualified] WHERE [Position] = 1
            """).ToDictionaryAsync(row => row.BadgeId, ct);

        var raceBadges = Catalog.Select(badge =>
        {
            var award = earned.GetValueOrDefault(badge.Id);
            return new RaceBadgeView(badge.Id, badge.Name, badge.Rule, award?.Id, award?.CompletedAt);
        }).ToArray();
        return [.. raceBadges, .. await CoopAchievements.ReadAsync(db, owner, ct), .. await CompetitionAchievements.ReadAsync(db, owner, ct)];
    }
}
