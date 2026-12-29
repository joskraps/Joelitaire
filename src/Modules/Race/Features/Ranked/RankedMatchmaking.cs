using System.Data;
using Joelitaire.Modules.Gameplay;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

public sealed class RankedMatchmaking(RaceDb db, TimeProvider time)
{
    internal const int DailyOpponentLimit = 3;
    private const int ReadyCheckSeconds = 30;

    public async Task<RankedQueueStatus> ReadAsync(string player, CancellationToken ct)
    {
        var match = await ActiveMatchAsync(player, ct).ConfigureAwait(false);
        if (match is not null) return new("match", MatchId: match);
        var entry = await db.RankedQueue.AsNoTracking().SingleOrDefaultAsync(item => item.PlayerId == player, ct)
            .ConfigureAwait(false);
        if (entry?.CooldownUntil is { } cooldown)
            return cooldown > time.GetUtcNow() ? new("cooldown", RetryAt: cooldown) : new("idle");
        return entry is null ? new("idle") : entry.OfferId is null ? new("waiting") :
            new("ready", OfferId: entry.OfferId, ReadyUntil: entry.ReadyUntil, Accepted: entry.Accepted);
    }

    internal async Task<RankedQueueStatus> ChangeAsync(ChangeRankedQueue command, CancellationToken ct)
    {
        await UpdateAsync(command, ct).ConfigureAwait(false);
        return await ReadAsync(command.Player, ct).ConfigureAwait(false);
    }

    internal Task TickAsync(CancellationToken ct) => UpdateAsync(null, ct);

    private Task<Guid?> ActiveMatchAsync(string player, CancellationToken ct) =>
        db.Rooms.Where(room => room.IsRanked && room.CompletedAt == null && (room.HostId == player || room.GuestId == player))
            .Select(room => (Guid?)room.Id).SingleOrDefaultAsync(ct);

    private Task UpdateAsync(ChangeRankedQueue? command, CancellationToken ct) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(async cancellation =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellation)
                .ConfigureAwait(false);
            var now = time.GetUtcNow();
            var queue = await db.RankedQueue.OrderBy(item => item.Position).ToListAsync(cancellation).ConfigureAwait(false);
            foreach (var expiredCooldown in queue.Where(item => item.CooldownUntil <= now).ToArray())
                Remove(queue, expiredCooldown);
            var expiredEntries = queue.Where(item => item.OfferId is not null && item.ReadyUntil <= now).ToArray();
            var expiredOffers = expiredEntries.Select(item => item.OfferId).Distinct().Count();
            foreach (var expired in expiredEntries)
            {
                if (expired.Accepted) expired.Requeue();
                else expired.Cooldown(now);
            }

            var outcome = command is null ? null :
                await ApplyAsync(command, queue, now, cancellation).ConfigureAwait(false);
            var offered = new List<DateTimeOffset?>();

            var waiting = queue.Where(item => item.OfferId is null && item.CooldownUntil is null).ToList();
            if (waiting.Count >= 2)
            {
                var day = RankedPeriod.Day(now.AddSeconds(RaceTiming.StartCountdownSeconds));
                var tomorrow = day.AddDays(1);
                var counts = await db.Rooms.Where(room => room.IsRanked && room.StartsAt >= day &&
                        room.StartsAt < tomorrow && (room.RankedWinner == null || room.RankedWinner != "void"))
                    .Select(room => new { room.HostId, GuestId = room.GuestId! }).ToListAsync(cancellation).ConfigureAwait(false);
                var pairCounts = counts.GroupBy(room => Pair(room.HostId, room.GuestId))
                    .ToDictionary(group => group.Key, group => group.Count());

                for (var i = 0; i < waiting.Count; i++)
                {
                    var first = waiting[i];
                    var secondIndex = waiting.FindIndex(i + 1, candidate =>
                        pairCounts.GetValueOrDefault(Pair(first.PlayerId, candidate.PlayerId)) < DailyOpponentLimit);
                    if (secondIndex < 0) continue;
                    var second = waiting[secondIndex];
                    first.OfferId = second.OfferId = Guid.NewGuid();
                    first.ReadyUntil = second.ReadyUntil = now.AddSeconds(ReadyCheckSeconds);
                    offered.Add(first.JoinedAt);
                    offered.Add(second.JoinedAt);
                    waiting.RemoveAt(secondIndex);
                }
            }
            await db.SaveChangesAsync(cancellation).ConfigureAwait(false);
            await transaction.CommitAsync(cancellation).ConfigureAwait(false);
            RaceTelemetry.QueueUpdated(queue.Count(item => item.OfferId is null && item.CooldownUntil is null));
            foreach (var joined in offered) RaceTelemetry.Offered(joined, now);
            for (var index = 0; index < offered.Count / 2; index++) RaceTelemetry.ReadyCheck("offered");
            for (var index = 0; index < expiredOffers; index++) RaceTelemetry.ReadyCheck("expired");
            if (outcome is not null) RaceTelemetry.ReadyCheck(outcome);
            if (outcome == "accepted") GameTelemetry.Started("ranked_race");
        }, ct);

    private async Task<string?> ApplyAsync(ChangeRankedQueue command, List<RankedQueueEntry> queue, DateTimeOffset now, CancellationToken ct)
    {
        var entry = queue.SingleOrDefault(item => item.PlayerId == command.Player);
        if (command.Action == "join")
        {
            if (entry is null && await ActiveMatchAsync(command.Player, ct).ConfigureAwait(false) is null)
            {
                var joined = new RankedQueueEntry { PlayerId = command.Player, JoinedAt = now };
                db.RankedQueue.Add(joined);
                queue.Add(joined);
            }
            return null;
        }
        if (entry is null || entry.CooldownUntil is not null) return null;
        if (command.Action == "leave" && entry.OfferId is null)
        {
            Remove(queue, entry);
            return null;
        }
        if (entry.OfferId is null || entry.OfferId != command.OfferId) return null;
        var opponent = queue.Single(item => item != entry && item.OfferId == entry.OfferId);
        if (command.Action == "decline")
        {
            opponent.Requeue();
            entry.Cooldown(now);
            return "declined";
        }
        if (command.Action != "accept") return null;
        entry.Accepted = true;
        if (!opponent.Accepted) return null;

        // Recheck against the actual start day if the accept arrived across midnight.
        var played = await CountPairAsync(db, entry.PlayerId, opponent.PlayerId, now.AddSeconds(RaceTiming.StartCountdownSeconds), ct).ConfigureAwait(false);
        if (played >= DailyOpponentLimit)
        {
            entry.Requeue();
            opponent.Requeue();
            return "opponent_cap";
        }

        var host = entry.Position < opponent.Position ? entry : opponent;
        var guest = host == entry ? opponent : entry;
        var room = new RaceRoom { HostId = host.PlayerId, GuestId = guest.PlayerId, IsRanked = true, GuaranteedSolvable = true };
        room.PrepareRanked(now);
        db.Rooms.Add(room);
        Remove(queue, host);
        Remove(queue, guest);
        return "accepted";
    }

    internal static Task<int> CountPairAsync(RaceDb db, string first, string second, DateTimeOffset start, CancellationToken ct)
    {
        var day = RankedPeriod.Day(start);
        var tomorrow = day.AddDays(1);
        return db.Rooms.CountAsync(room => room.IsRanked && room.StartsAt >= day && room.StartsAt < tomorrow &&
            (room.RankedWinner == null || room.RankedWinner != "void") &&
            ((room.HostId == first && room.GuestId == second) ||
             (room.HostId == second && room.GuestId == first)), ct);
    }

    private void Remove(List<RankedQueueEntry> queue, RankedQueueEntry entry)
    {
        db.RankedQueue.Remove(entry);
        queue.Remove(entry);
    }

    private static (string, string) Pair(string first, string second) =>
        string.CompareOrdinal(first, second) <= 0 ? (first, second) : (second, first);
}
