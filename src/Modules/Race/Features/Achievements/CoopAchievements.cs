using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

internal static class CoopAchievements
{
    private sealed record Win(Guid Id, DateTimeOffset CompletedAt);

    internal static async Task<RaceBadgeView[]> ReadAsync(RaceDb db, string owner, CancellationToken ct)
    {
        var wins = db.CoopRooms.AsNoTracking().Where(room => !room.Competitive && room.Status == "won" && room.CompletedAt != null &&
            (room.HostId == owner || room.GuestId == owner));
        var first = await wins.OrderBy(room => room.CompletedAt).ThenBy(room => room.Id)
            .Take(5).Select(room => new Win(room.Id, room.CompletedAt!.Value)).ToArrayAsync(ct);
        var partners = await db.Database.SqlQuery<Win>($"""
            SELECT TOP (3) [Id], [CompletedAt] FROM (
                SELECT [Id], [CompletedAt], ROW_NUMBER() OVER (
                    PARTITION BY CASE WHEN [HostId] = {owner} THEN [GuestId] ELSE [HostId] END
                    ORDER BY [CompletedAt], [Id]) AS [Position]
                FROM [CoopRooms]
                WHERE [Competitive] = 0 AND [Status] = 'won' AND [CompletedAt] IS NOT NULL AND ([HostId] = {owner} OR [GuestId] = {owner})
            ) AS [Wins] WHERE [Position] = 1 ORDER BY [CompletedAt], [Id]
            """).ToArrayAsync(ct);
        var repeat = await db.Database.SqlQuery<Win>($"""
            SELECT TOP (1) [Id], [CompletedAt] FROM (
                SELECT [Id], [CompletedAt], ROW_NUMBER() OVER (
                    PARTITION BY CASE WHEN [HostId] = {owner} THEN [GuestId] ELSE [HostId] END
                    ORDER BY [CompletedAt], [Id]) AS [Position]
                FROM [CoopRooms]
                WHERE [Competitive] = 0 AND [Status] = 'won' AND [CompletedAt] IS NOT NULL AND ([HostId] = {owner} OR [GuestId] = {owner})
            ) AS [Wins] WHERE [Position] = 2 ORDER BY [CompletedAt], [Id]
            """).ToArrayAsync(ct);
        return [
            Badge("coop-first-win", "Better Together", "Win a private co-op game.", 1, first),
            Badge("coop-five-wins", "In Sync", "Win five private co-op games.", 5, first),
            new("coop-repeat-partner", "Dynamic Duo", "Win twice with the same partner.",
                repeat.FirstOrDefault()?.Id, repeat.FirstOrDefault()?.CompletedAt, 2, repeat.Length == 1 ? 2 : Math.Min(1, first.Length)),
            Badge("coop-three-partners", "Team Player", "Win with three different partners.", 3, partners),
        ];
    }

    private static RaceBadgeView Badge(string id, string name, string rule, int goal, Win[] wins)
    {
        var earned = wins.Length >= goal ? wins[goal - 1] : null;
        return new(id, name, rule, earned?.Id, earned?.CompletedAt, goal, Math.Min(goal, wins.Length));
    }
}
