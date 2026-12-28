using System.Data;
using System.Text.Json;
using Joelitaire.Modules.Gameplay;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Solo;

public sealed class StartWeeklyRunHandler(SoloDb database, TimeProvider time)
    : ICommandHandler<StartWeeklyRun, WeeklyRunStart>
{
    public ValueTask<WeeklyRunStart> Handle(StartWeeklyRun command, CancellationToken cancellation) =>
        StartAsync(database, time, command.Owner, daily: false, cancellation);

    internal static async ValueTask<WeeklyRunStart> StartAsync(SoloDb database, TimeProvider time,
        string owner, bool daily, CancellationToken cancellation, bool practice = false)
    {
        return await database.Database.CreateExecutionStrategy().ExecuteAsync(async ct =>
        {
            database.ChangeTracker.Clear();
            await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
                .ConfigureAwait(false);
            var now = time.GetUtcNow();
            var period = daily ? DailyPeriod.Start(now) : WeeklyPeriod.Start(now);
            var active = await database.Games.SingleOrDefaultAsync(game => game.OwnerId == owner &&
                (practice ? game.DailyPracticeDay == period : game.RankedPeriodStart != null) && game.Outcome == "inProgress", ct).ConfigureAwait(false);
            if (active is not null)
            {
                var game = active.RestoreRankedOrVoid(now);
                if (game is not null && !game.Expire(now))
                    return new WeeklyRunStart(active.Id, active.IsDaily);
                if (game is not null)
                    active.Save(game, game.Read(now), now);
                await database.SaveChangesAsync(ct).ConfigureAwait(false);
            }

            var attempts = database.Games.Where(game => game.OwnerId == owner &&
                game.RankedPeriodStart == period && game.IsDaily == daily && game.Outcome != "void");
            var count = await attempts.CountAsync(ct).ConfigureAwait(false);
            var solved = daily && await attempts.AnyAsync(game => game.Outcome == "won", ct).ConfigureAwait(false);
            var locked = solved || count >= (daily ? DailyPeriod.AttemptLimit : WeeklyPeriod.AttemptLimit);
            if (practice ? !locked || await attempts.AnyAsync(game => game.Outcome == "inProgress", ct).ConfigureAwait(false) : locked)
            {
                await transaction.CommitAsync(ct).ConfigureAwait(false);
                if (active is not null) SoloTelemetry.RecordSettlement(active, time);
                return new WeeklyRunStart(null);
            }

            var board = daily ? await LoadDailyBoardAsync(database, period, ct).ConfigureAwait(false)
                : await LoadWeeklyBoardAsync(database, period, count, ct).ConfigureAwait(false);
            var deal = SoloGame.Deal(board, 1, deadline: practice ? null : time.GetUtcNow().AddMinutes(10), timerMinutes: 10);
            var view = deal.Read(now);
            database.Games.Add(new SoloRecord
            {
                Id = view.Id, OwnerId = owner, RankedPeriodStart = practice ? null : period, IsDaily = daily, Outcome = view.Outcome,
                DailyAttempt = daily && !practice ? count + 1 : null, DailyPracticeDay = practice ? period : null,
                State = JsonSerializer.Serialize(deal.Snapshot()), DrawCount = 1, TimerMinutes = 10,
                Score = view.Score, Deadline = view.Deadline,
            });
            await database.SaveChangesAsync(ct).ConfigureAwait(false);
            await transaction.CommitAsync(ct).ConfigureAwait(false);
            if (active is not null) SoloTelemetry.RecordSettlement(active, time);
            GameTelemetry.Started(SoloTelemetry.Mode(!daily, daily));
            return new WeeklyRunStart(view.Id, daily);
        }, cancellation).ConfigureAwait(false);
    }

    private static async Task<KlondikeBoard> LoadWeeklyBoardAsync(SoloDb database, DateTimeOffset week, int index, CancellationToken ct)
    {
        var schedule = await database.WeeklyDealSchedules.FindAsync([week], ct).ConfigureAwait(false);
        if (schedule is not null)
            return KlondikeBoard.Restore(JsonSerializer.Deserialize<BoardSnapshot[]>(schedule.Boards)![index]);

        // An in-progress legacy week keeps one assignment policy for all entrants.
        if (await database.Games.AnyAsync(game => game.RankedPeriodStart == week && !game.IsDaily, ct).ConfigureAwait(false))
            return VerifiedDeals.Choose(1);

        var boards = VerifiedDeals.ChooseDistinct(1, WeeklyPeriod.AttemptLimit);
        database.WeeklyDealSchedules.Add(new WeeklyDealSchedule(week, JsonSerializer.Serialize(boards)));
        return KlondikeBoard.Restore(boards[index]);
    }

    private static async Task<KlondikeBoard> LoadDailyBoardAsync(SoloDb database, DateTimeOffset day, CancellationToken ct)
    {
        var assigned = await database.DailyDeals.FindAsync([day], ct).ConfigureAwait(false);
        if (assigned is not null)
            return KlondikeBoard.Restore(JsonSerializer.Deserialize<BoardSnapshot>(assigned.Board)!);

        var board = VerifiedDeals.Choose(1);
        database.DailyDeals.Add(new DailyDeal(day, JsonSerializer.Serialize(board.Snapshot())));
        return board;
    }
}
