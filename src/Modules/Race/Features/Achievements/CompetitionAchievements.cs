using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

internal static class CompetitionAchievements
{
    private sealed record Win(Guid Id, DateTimeOffset CompletedAt);

    internal static async Task<RaceBadgeView[]> ReadAsync(RaceDb db, string owner, CancellationToken ct)
    {
        var wins = db.CoopRooms.AsNoTracking().Where(room => room.Competitive && room.Status == "finished" &&
            room.CompletedAt != null && room.DecidedBy != "forfeit" &&
            (room.HostId == owner && room.Winner == "host" || room.GuestId == owner && room.Winner == "guest"));
        var first = await wins.OrderBy(room => room.CompletedAt).ThenBy(room => room.Id).Take(5)
            .Select(room => new Win(room.Id, room.CompletedAt!.Value)).ToArrayAsync(ct);
        var finished = await wins.Where(room => room.DecidedBy == "completed").OrderBy(room => room.CompletedAt)
            .ThenBy(room => room.Id).Take(1).Select(room => new Win(room.Id, room.CompletedAt!.Value)).ToArrayAsync(ct);
        var tactical = await wins.Where(room => room.DecidedBy == "passes" || room.DecidedBy == "stalled")
            .OrderBy(room => room.CompletedAt).ThenBy(room => room.Id).Take(1).Select(room => new Win(room.Id, room.CompletedAt!.Value)).ToArrayAsync(ct);
        return [
            Badge("competition-first-win", "First Challenger", "Win a shared-board competition by play.", 1, first),
            Badge("competition-finish", "Foundation Finisher", "Win a shared-board competition with all foundations complete.", 1, finished),
            Badge("competition-tactical", "Tactical Victory", "Win a shared-board competition on points before the board is complete.", 1, tactical),
            Badge("competition-five-wins", "Board Champion", "Win five shared-board competitions by play.", 5, first)
        ];
    }

    private static RaceBadgeView Badge(string id, string name, string rule, int goal, Win[] wins)
    {
        var award = wins.Length >= goal ? wins[goal - 1] : null;
        return new(id, name, rule, award?.Id, award?.CompletedAt, goal, Math.Min(goal, wins.Length));
    }
}
