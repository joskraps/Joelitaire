using Joelitaire.Modules.Gameplay;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

internal sealed class BotMatchStore(IServiceScopeFactory scopes, TimeProvider time)
{
    private readonly SemaphoreSlim gate = new(1);

    public Task<BotMatchView> StartAsync(string owner, StartBotMatch settings, BotDifficulty difficulty, CancellationToken ct) =>
        UseAsync(async db =>
        {
            var now = time.GetUtcNow();
            var entry = new BotMatchRecord
            {
                OwnerId = owner, DrawCount = settings.DrawCount, CountdownMinutes = settings.CountdownMinutes,
                Difficulty = difficulty, GuaranteedSolvable = settings.GuaranteedSolvable, StartsAt = now.AddSeconds(RaceTiming.StartCountdownSeconds)
            };
            var match = new BotExhibitionMatch(ExhibitionDeals.Choose(entry.DrawCount, entry.GuaranteedSolvable), entry.DrawCount, entry.CountdownMinutes, difficulty, entry.StartsAt, clockStartsOnPlay: true);
            var view = BotMatchView.Read(entry.Id, entry.DrawCount, match, now);
            entry.Save(match, view);
            await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                await using var transaction = await db.Database.BeginTransactionAsync(ct);
                await db.BotMatches.Where(item => item.OwnerId == owner && item.Active && item.Id != entry.Id)
                    .ExecuteUpdateAsync(update => update.SetProperty(item => item.Active, false), ct);
                if (!await db.BotMatches.AnyAsync(item => item.Id == entry.Id, ct))
                {
                    db.Entry(entry).State = EntityState.Added;
                    await db.SaveChangesAsync(ct);
                }
                await transaction.CommitAsync(ct);
            });
            GameTelemetry.Started("bot_exhibition");
            return view;
        }, ct);

    public Task<BotMatchView?> ReadAsync(string owner, Guid? id, CancellationToken ct) => UseAsync(async db =>
    {
        var entry = await db.BotMatches.AsNoTracking().SingleOrDefaultAsync(item => item.OwnerId == owner &&
            (id == null ? item.Active : item.Id == id && (item.Active || item.CompletedAt != null)), ct);
        return entry is null ? null : BotMatchView.Read(entry.Id, entry.DrawCount, entry.Restore(), time.GetUtcNow());
    }, ct);

    public Task<(BotMatchView? View, bool Accepted, bool Replay)> ApplyAsync(string owner, Guid id, BotMatchCommand command,
        CancellationToken ct, GameplayCommandMeasurement? measurement = null) =>
        UseAsync(async db =>
        {
            BotMatchRecord? settled = null;
            var rejected = "invalid";
            var result = await RaceCommandReceipt.ExecuteAsync<BotMatchView>(db, id, owner, command, async () =>
            {
                settled = null;
                rejected = "invalid";
                var entry = await db.BotMatches.SingleOrDefaultAsync(item => item.Id == id && item.OwnerId == owner &&
                    (item.Active || item.CompletedAt != null), CancellationToken.None);
                if (entry is null)
                    return (null, false);

                var now = time.GetUtcNow();
                var match = entry.Restore();
                var action = new BotAction(command.Action, command.From, command.To, command.Count ?? 1);
                if (match.Player.Version != command.ExpectedVersion) rejected = "stale_version";
                var accepted = match.ApplyPlayerAction(action, command.ExpectedVersion, now);
                var view = BotMatchView.Read(id, entry.DrawCount, match, now);
                if (accepted || view.Revision != entry.Revision)
                {
                    var wasActive = entry.CompletedAt is null;
                    entry.Save(match, view);
                    if (wasActive && entry.CompletedAt is not null) settled = entry;
                    await db.SaveChangesAsync(CancellationToken.None);
                }
                return (view, accepted);
            }, CancellationToken.None);
            if (measurement is not null)
                measurement.Outcome = result.Replay ? "replay" : result.Accepted ? "applied" : rejected;
            if (!result.Replay && settled is not null) RaceTelemetry.Settle(settled, time);
            return result;
        }, ct);

    public Task<List<(string Owner, BotMatchView View)>> AdvanceAsync(CancellationToken ct) => UseAsync(async db =>
    {
        var now = time.GetUtcNow();
        var due = await db.BotMatches.Where(item => item.Active && item.DueAt <= now)
            .OrderBy(item => item.DueAt).Take(64).ToListAsync(ct);
        var updates = new List<(string, BotMatchView)>(due.Count);
        var settled = new List<BotMatchRecord>();
        foreach (var entry in due)
        {
            var match = entry.Restore();
            match.Tick(now);
            var view = BotMatchView.Read(entry.Id, entry.DrawCount, match, now);
            entry.Save(match, view);
            if (entry.CompletedAt is not null) settled.Add(entry);
            updates.Add((entry.OwnerId, view));
        }

        if (updates.Count > 0)
            await db.SaveChangesAsync(ct);
        foreach (var entry in settled) RaceTelemetry.Settle(entry, time);
        return updates;
    }, ct);

    private async Task<T> UseAsync<T>(Func<RaceDb, Task<T>> operation, CancellationToken ct)
    {
        await gate.WaitAsync(ct);
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            return await operation(scope.ServiceProvider.GetRequiredService<RaceDb>());
        }
        finally
        {
            gate.Release();
        }
    }
}
