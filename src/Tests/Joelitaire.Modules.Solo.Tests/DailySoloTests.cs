using Joelitaire.Foundations.Eventing;
using Microsoft.AspNetCore.Builder;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Joelitaire.Modules.Solo.Tests;

public sealed class DailySoloTests
{
    private static readonly DateTimeOffset Midnight = new(2026, 12, 15, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Daily_period_changes_at_UTC_midnight_regardless_of_local_offset()
    {
        Assert.Equal(Midnight.AddDays(-1), DailyPeriod.Start(Midnight.AddTicks(-1)));
        Assert.Equal(Midnight, DailyPeriod.Start(Midnight.ToOffset(TimeSpan.FromHours(-5))));
    }

    [Theory]
    [InlineData(2100, true, 1, 2100)]
    [InlineData(2100, true, 2, 1785)]
    [InlineData(2101, true, 3, 1470)]
    [InlineData(1001, true, 3, 1000)]
    [InlineData(999, false, 3, 999)]
    [InlineData(-999, false, 2, -999)]
    public void Completion_multiplier_preserves_completion_precedence(long score, bool won, int attempt, long expected)
    {
        Assert.Equal(expected, DailyPeriod.AdjustScore(score, won, attempt));
    }

    [SqlServerFact]
    public async Task Daily_board_is_shared_and_attempts_and_rankings_stay_in_the_start_day()
    {
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("JOELITAIRE_SOLO_TEST_SQL"))
        {
            InitialCatalog = $"JoelitaireDailyTest_{Guid.NewGuid():N}",
        };
        var builder = WebApplication.CreateBuilder();
        builder.Configuration["ConnectionStrings:joelitaire"] = connection.ConnectionString;
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddJoelitaireEventing(builder.Configuration);
        new SoloModule().Add(builder);
        await using var app = builder.Build();
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SoloDb>();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var ct = timeout.Token;
        var clock = new TestClock { Now = Midnight.AddMinutes(-1) };
        var firstDay = DailyPeriod.Start(clock.Now);

        async Task<WeeklyRunStart> Start(string player, bool daily = true)
        {
            await using var request = app.Services.CreateAsyncScope();
            var requestDb = request.ServiceProvider.GetRequiredService<SoloDb>();
            return daily ? await new StartDailyRunHandler(requestDb, clock).Handle(new(player), ct)
                : await new StartWeeklyRunHandler(requestDb, clock).Handle(new(player), ct);
        }

        async Task Finish(Guid id, long? score, string outcome, int seconds)
        {
            var row = await db.Games.SingleAsync(game => game.Id == id, ct);
            row.Score = score;
            row.Outcome = outcome;
            row.Deadline = clock.Now.AddMinutes(10);
            row.CompletedAt = clock.Now.AddSeconds(seconds);
            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();
        }

        try
        {
            await db.Database.MigrateAsync(ct);
            await scope.ServiceProvider.GetRequiredService<EventingDb>().Database.MigrateAsync(ct);

            var starts = await Task.WhenAll(Start("fast"), Start("slow"));
            var fast = starts[0].GameId!.Value;
            var slow = starts[1].GameId!.Value;
            var assigned = await db.Games.AsNoTracking().Where(game => game.Id == fast || game.Id == slow)
                .Select(game => game.State).ToListAsync(ct);
            Assert.Equal(assigned[0], assigned[1]);
            Assert.Equal(1, await db.DailyDeals.CountAsync(ct));
            Assert.Equal(fast, (await Start("fast")).GameId);
            var weekly = await Start("fast", daily: false);
            Assert.Equal(fast, weekly.GameId);
            Assert.True(weekly.IsDaily);
            var equallyFast = (await Start("equally-fast")).GameId!.Value;
            var unfinished = (await Start("unfinished")).GameId!.Value;
            var alsoUnfinished = (await Start("also-unfinished")).GameId!.Value;
            var voided = (await Start("voided")).GameId!.Value;
            await Finish(voided, null, "void", 2);
            var replacement = (await Start("voided")).GameId!.Value;
            Assert.NotEqual(voided, replacement);
            Assert.Equal(1, (await db.Games.AsNoTracking().SingleAsync(game => game.Id == replacement, ct)).DailyAttempt);

            await Finish(fast, 2100, "won", 30);
            await Finish(slow, 2100, "won", 45);
            await Finish(equallyFast, 2100, "won", 30);
            await Finish(unfinished, 25, "lost", 10);
            await Finish(alsoUnfinished, 25, "lost", 40);
            Assert.Null((await Start("fast")).GameId);
            var second = (await Start("unfinished")).GameId!.Value;
            var secondRow = await db.Games.AsNoTracking().SingleAsync(game => game.Id == second, ct);
            Assert.Equal(2, secondRow.DailyAttempt);
            Assert.Equal(assigned[0], secondRow.State);
            await Finish(second, 10, "lost", 20);
            var third = (await Start("unfinished")).GameId!.Value;
            Assert.Equal(3, (await db.Games.AsNoTracking().SingleAsync(game => game.Id == third, ct)).DailyAttempt);
            await Finish(third, 20, "lost", 30);
            Assert.Null((await Start("unfinished")).GameId);

            var crossing = (await Start("crossing")).GameId!.Value;
            clock.Now = Midnight;
            Assert.Equal(crossing, (await Start("crossing")).GameId);
            await Finish(crossing, 1, "lost", 80);
            var next = (await Start("crossing")).GameId!.Value;
            Assert.NotEqual(crossing, next);
            Assert.Equal(Midnight, (await db.Games.AsNoTracking().SingleAsync(game => game.Id == next, ct)).RankedPeriodStart);
            Assert.Equal(2, await db.DailyDeals.CountAsync(ct));

            var rankings = await WeeklyStandings.ReadAsync(db, firstDay, "fast", 1, ct, daily: true);
            Assert.Equal(new long[] { 1, 1, 3, 4, 4, 6 }, rankings.Select(row => row.Rank));
            Assert.Equal(3, Assert.Single(rankings, row => row.OwnerId == "slow").Rank);
            Assert.Equal(1, Assert.Single(rankings, row => row.OwnerId == "slow").SolveAttempt);
            Assert.Equal(25, Assert.Single(rankings, row => row.OwnerId == "unfinished").Score);
            Assert.Empty(await WeeklyStandings.ReadAsync(db, Midnight, "fast", 1, ct, daily: true));
            Assert.Empty(await WeeklyStandings.ReadAsync(db, WeeklyPeriod.Start(Midnight), "fast", 1, ct));

            await Finish((await Start("fast")).GameId!.Value, 2100, "won", 60);
            var summary = await new SoloResultsReader(db).ReadRankedSummaryAsync("fast", clock.Now, ct);
            Assert.Equal(new RankedSoloResult(2100, 1), summary.Daily.Current);
            Assert.Equal(new RankedSoloResult(2100, 1), summary.Daily.AllTime);
            var slowSummary = await new SoloResultsReader(db).ReadRankedSummaryAsync("slow", clock.Now, ct);
            Assert.Null(slowSummary.Daily.Current);
            Assert.Equal(new RankedSoloResult(2100, 3), slowSummary.Daily.AllTime);
            Assert.Null(slowSummary.Weekly.AllTime);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; }
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
