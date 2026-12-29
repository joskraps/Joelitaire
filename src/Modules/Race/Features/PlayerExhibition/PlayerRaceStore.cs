using Microsoft.Extensions.Logging;
using Joelitaire.Foundations.Web;
using Joelitaire.Modules.Gameplay;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

internal sealed class PlayerRaceStore(IServiceScopeFactory scopes, TimeProvider time, RealtimePublisher realtime, ILogger<PlayerRaceStore> logger)
{
    private readonly RaceReceiptQueue receiptQueue = new(time);

    public async Task<PlayerRaceView?> ReadAsync(string player, Guid id, CancellationToken cancellation, bool ranked = false)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RaceDb>();
        var room = await FindRoomAsync(db.Rooms.AsNoTracking(), player, id, cancellation, ranked);
        if (room is null) return null;
        var now = time.GetUtcNow();
        var match = Restore(room);
        return match is null ? PlayerRaceView.Void(room, now) : PlayerRaceView.Read(room, match, room.HostId == player, now);
    }

    private static Task<RaceRoom?> FindRoomAsync(IQueryable<RaceRoom> rooms, string player, Guid id,
        CancellationToken cancellation, bool ranked) => rooms.SingleOrDefaultAsync(item => item.Id == id && item.IsRanked == ranked && (ranked || item.StartsAt != null) &&
            (item.HostId == player || item.GuestId == player), cancellation);

    public Task<(PlayerRaceView? View, bool Accepted)> HandleAsync(string player, Guid id, BotMatchCommand? command, CancellationToken cancellation, bool ranked = false, GameplayCommandMeasurement? measurement = null) =>
        Enqueue<(PlayerRaceView?, bool)>(id, cancellation, async (db, receipt) =>
        {
            // Once admitted, an action keeps its place even if the client disconnects.
            var operationToken = command is null ? cancellation : CancellationToken.None;
            var now = receipt.At;
            var room = await FindRoomAsync(db.Rooms, player, id, operationToken, ranked);
            if (room is null)
            {
                if (measurement is not null) measurement.Outcome = "not_found";
                return (null, false);
            }

            var host = room.HostId == player;
            var changed = false;
            var settled = false;
            var recovered = false;
            var expired = 0;
            var rejected = "invalid";

            async Task<(PlayerRaceView? View, bool Accepted)> ApplyAsync()
            {
                // The receipt transaction may retry with a fresh change tracker.
                settled = false;
                recovered = false;
                expired = 0;
                rejected = "invalid";
                room = await FindRoomAsync(db.Rooms, player, id, operationToken, ranked);
                if (room is null)
                    return (null, false);

                var match = Restore(room);
                if (match is null)
                {
                    if (room.CompletedAt is null)
                    {
                        room.VoidRankedMatch(now);
                        await db.SaveChangesAsync(operationToken);
                        changed = true;
                        settled = true;
                    }
                    return (PlayerRaceView.Void(room, now), false);
                }
                if (room.StartsAt is null)
                {
                    if (room.NextUpdateAt <= now)
                        room.VoidRankedMatch(now);
                    else if (command is null && room.AcknowledgeScreen(host, now))
                    {
                        var start = now.AddSeconds(RaceTiming.StartCountdownSeconds);
                        if (await RankedMatchmaking.CountPairAsync(db, room.HostId, room.GuestId!, start, operationToken) >= RankedMatchmaking.DailyOpponentLimit)
                            room.VoidRankedMatch(now);
                        else
                            room.ScheduleRankedStart(start);
                    }

                    await db.SaveChangesAsync(operationToken);
                    settled = room.CompletedAt is not null;
                    changed = settled || room.StartsAt is not null;
                    return (settled ? PlayerRaceView.Void(room, now) : PlayerRaceView.Read(room, match, host, now), command is null);
                }
                var reconnecting = room.IsDisconnected(host, now);
                var updateDue = room.NextUpdateAt <= now;
                var priorHostVersion = match.Host.Version;
                var priorGuestVersion = match.Guest.Version;
                expired = Advance(room, match, now);

                var accepted = command is null;
                if (match.Winner is null && now >= room.StartsAt)
                {
                    var run = match.Run(host);
                    if (run.EndedAt is null)
                        room.Contact(host, now);
                    if (command is not null && run.Version != command.ExpectedVersion) rejected = "stale_version";
                    if (reconnecting && run.EndedAt is null) recovered = true;
                    if (command is not null && run.Version == command.ExpectedVersion)
                    {
                        accepted = match.Apply(host, new(command.Action, command.From, command.To, command.Count ?? 1), now);
                    }
                }

                if (room.CompletedAt is null)
                {
                    room.SaveMatch(match, now);
                    settled = room.CompletedAt is not null;
                    await db.SaveChangesAsync(operationToken);
                }

                changed = updateDue || accepted && command is not null || reconnecting && match.Run(host).EndedAt is null ||
                    priorHostVersion != match.Host.Version || priorGuestVersion != match.Guest.Version;
                return (PlayerRaceView.Read(room, match, host, now), accepted);
            }

            try
            {
                if (command is null)
                {
                    var result = await ApplyAsync();
                    RecordCommitted();
                    if (changed && room is not null)
                        await PublishAsync(room, Restore(room), now);
                    return result;
                }

                var (view, accepted, replay) = await RaceCommandReceipt.ExecuteAsync(
                    db, id, player, command, ApplyAsync, operationToken);
                if (measurement is not null) measurement.Outcome = replay ? "replay" : accepted ? "applied" : rejected;
                if (!replay) RecordCommitted();
                if (!replay && changed && room is not null)
                    await PublishAsync(room, Restore(room), now);
                return (view, accepted);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (measurement is not null) measurement.Outcome = "stale_version";
                logger.LogWarning("Room {RoomId} changed before receipt {ReceiptSequence} could commit.", id, receipt.Sequence);
                return (await ReadAsync(player, id, operationToken, ranked), false);
            }
            void RecordCommitted()
            {
                if (room is null) return;
                if (settled) RaceTelemetry.Settle(room, Restore(room), time);
                if (!ranked) return;
                if (recovered) RaceTelemetry.Reconnect("reconnected");
                for (var index = 0; index < expired; index++) RaceTelemetry.Reconnect("grace_expired");
            }
        });

    public async Task AdvanceAsync(CancellationToken cancellation, bool exhibition = true, bool ranked = false)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RaceDb>();
        var now = time.GetUtcNow();
        var ids = await db.Rooms.Where(item => item.NextUpdateAt <= now && (item.IsRanked ? ranked : exhibition))
            .OrderBy(item => item.NextUpdateAt).ThenBy(item => item.Id)
            .Select(item => item.Id).Take(64).ToListAsync(cancellation);

        foreach (var id in ids)
            await Enqueue(id, cancellation, async (roomDb, receipt) =>
            {
                var room = await roomDb.Rooms.SingleOrDefaultAsync(
                    item => item.Id == id && item.NextUpdateAt <= receipt.At, cancellation);
                if (room is null)
                    return false;

                var match = room.StartsAt is null ? null : Restore(room);
                if (match is null) room.VoidRankedMatch(receipt.At);
                var expired = match is null ? 0 : Advance(room, match, receipt.At);
                if (match is not null) room.SaveMatch(match, receipt.At);
                await roomDb.SaveChangesAsync(cancellation);
                RaceTelemetry.Settle(room, match, time);
                if (room.IsRanked)
                    for (var index = 0; index < expired; index++) RaceTelemetry.Reconnect("grace_expired");
                await PublishAsync(room, match, receipt.At);
                return true;
            });
    }

    private static int Advance(RaceRoom room, PlayerRaceMatch match, DateTimeOffset now)
    {
        var hostWasPlaying = match.Host.EndedAt is null;
        var guestWasPlaying = match.Guest.EndedAt is null;
        room.Advance(match, now);
        return (hostWasPlaying && match.Host.Status == "conceded" ? 1 : 0) +
            (guestWasPlaying && match.Guest.Status == "conceded" ? 1 : 0);
    }

    private PlayerRaceMatch? Restore(RaceRoom room)
    {
        if (room.RankedWinner == "void") return null;
        try { return room.RestoreMatch(); }
        catch (Exception error) when (room.IsRanked && error is System.Text.Json.JsonException or InvalidOperationException or NullReferenceException)
        {
            logger.LogWarning(error, "Could not recover ranked race {RoomId}.", room.Id);
            return null;
        }
    }

    private async Task PublishAsync(RaceRoom room, PlayerRaceMatch? match, DateTimeOffset now)
    {
        await realtime.PublishAsync(room.HostId, new(Guid.NewGuid(), "race.player", match is null ? PlayerRaceView.Void(room, now) : PlayerRaceView.Read(room, match, true, now)),
            CancellationToken.None);
        await realtime.PublishAsync(room.GuestId!, new(Guid.NewGuid(), "race.player", match is null ? PlayerRaceView.Void(room, now) : PlayerRaceView.Read(room, match, false, now)),
            CancellationToken.None);
    }

    private Task<T> Enqueue<T>(Guid id, CancellationToken cancellation,
        Func<RaceDb, RaceReceiptQueue.Receipt, Task<T>> operation) =>
        receiptQueue.Enqueue(id, cancellation, async receipt =>
        {
            await using var scope = scopes.CreateAsyncScope();
            return await operation(scope.ServiceProvider.GetRequiredService<RaceDb>(), receipt);
        });
}
