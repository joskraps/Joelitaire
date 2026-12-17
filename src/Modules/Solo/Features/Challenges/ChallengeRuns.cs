using System.Data;
using System.Text.Json;
using Joelitaire.Modules.Gameplay;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Solo;

internal sealed class ChallengeRuns(SoloDb db, TimeProvider time)
{
    internal async Task<ChallengeOverview> OverviewAsync(string owner, CancellationToken ct)
    {
        var day = DailyPeriod.Start(time.GetUtcNow());
        var assigned = await db.ChallengeDeals.AsNoTracking().SingleOrDefaultAsync(row => row.Day == day, ct);
        var challenge = assigned is null ? SoloChallenge.ForDay(DayNumber(day)) : SoloChallenge.ForKind(assigned.Kind);
        var attempts = db.Games.AsNoTracking().Where(row => row.OwnerId == owner && row.ChallengeDay == day);
        var active = await attempts.Where(row => row.Outcome == "inProgress").Select(row => (Guid?)row.Id).SingleOrDefaultAsync(ct);
        var cleared = await attempts.AnyAsync(row => row.Outcome == "won", ct);
        return new(day, day.AddDays(1), challenge.Name, challenge.Rule, challenge.DrawCount, active, cleared);
    }

    internal async Task<Guid> StartAsync(string owner, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var day = DailyPeriod.Start(now);
        var assigned = await AssignAsync(day, ct);
        return await db.Database.CreateExecutionStrategy().ExecuteAsync(async cancellation =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellation);
            var active = await db.Games.FromSqlInterpolated($"""
                SELECT * FROM [SoloGames] WITH (UPDLOCK, HOLDLOCK)
                WHERE [OwnerId] = {owner} AND [ChallengeDay] = {day} AND [Outcome] = 'inProgress'
                """).AsNoTracking().SingleOrDefaultAsync(cancellation);
            if (active is not null)
                return active.Id;

            var challenge = SoloChallenge.ForKind(assigned.Kind);
            var board = KlondikeBoard.Restore(JsonSerializer.Deserialize<BoardSnapshot>(assigned.Board)!);
            var game = SoloGame.Deal(board, challenge.DrawCount, deadline: null, challenge: challenge);
            var view = game.Read(now);
            db.Games.Add(new SoloRecord
            {
                Id = view.Id, OwnerId = owner, ChallengeDay = day, ChallengeKind = challenge.Kind,
                DrawCount = view.DrawCount, Outcome = view.Outcome, Score = view.Score,
                State = JsonSerializer.Serialize(game.Snapshot()),
            });
            await db.SaveChangesAsync(cancellation);
            await transaction.CommitAsync(cancellation);
            GameTelemetry.Started(SoloTelemetry.Mode(weekly: false, daily: false, challenge: true));
            return view.Id;
        }, ct);
    }

    private async Task<ChallengeDeal> AssignAsync(DateTimeOffset day, CancellationToken ct)
    {
        var deals = db.ChallengeDeals.AsNoTracking();
        var assigned = await deals.SingleOrDefaultAsync(row => row.Day == day, ct);
        if (assigned is not null)
            return assigned;

        var number = DayNumber(day);
        var challenge = SoloChallenge.ForDay(number);
        var board = JsonSerializer.Serialize(challenge.Deal(number).Snapshot());
        var kind = (int)challenge.Kind;
        await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO [SoloChallengeDeals] ([Day], [Kind], [Board])
                SELECT {day}, {kind}, {board}
                WHERE NOT EXISTS (
                    SELECT 1 FROM [SoloChallengeDeals] WITH (UPDLOCK, HOLDLOCK) WHERE [Day] = {day}
                );
                """, ct));
        return await deals.SingleAsync(row => row.Day == day, ct);
    }

    private static int DayNumber(DateTimeOffset day) => DateOnly.FromDateTime(day.UtcDateTime).DayNumber;
}
