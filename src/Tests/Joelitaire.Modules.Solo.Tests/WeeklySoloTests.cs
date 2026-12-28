using Joelitaire.Foundations.Eventing;
using Microsoft.AspNetCore.Builder;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Joelitaire.Modules.Solo.Tests;

public sealed class WeeklySoloTests
{
    private static readonly DateTimeOffset Monday = new(2026, 12, 14, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Week_changes_at_midnight_UTC_on_Monday()
    {
        Assert.Equal(Monday.AddDays(-7), WeeklyPeriod.Start(Monday.AddTicks(-1)));
        Assert.Equal(Monday, WeeklyPeriod.Start(Monday));
        Assert.Equal(Monday, WeeklyPeriod.Start(Monday.ToOffset(TimeSpan.FromHours(-5))));
        Assert.Equal(Monday, WeeklyPeriod.Start(Monday.AddDays(6)));
    }

    [SqlServerFact]
    public async Task Attempts_resume_limit_and_reset_and_rank_only_best_scores()
    {
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("JOELITAIRE_SOLO_TEST_SQL"))
        {
            InitialCatalog = $"JoelitaireWeeklyTest_{Guid.NewGuid():N}",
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
        var clock = new TestClock { Now = Monday.AddMinutes(-2) };

        async Task<Guid?> Start(string player)
        {
            await using var request = app.Services.CreateAsyncScope();
            return (await new StartWeeklyRunHandler(request.ServiceProvider.GetRequiredService<SoloDb>(), clock)
                .Handle(new StartWeeklyRun(player), ct)).GameId;
        }

        async Task Finish(Guid id, long? score, string outcome = "lost")
        {
            var row = await db.Games.SingleAsync(game => game.Id == id, ct);
            row.Score = score;
            row.Outcome = outcome;
            row.CompletedAt = clock.Now;
            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();
        }

        Task<SoloRecord> Read(Guid id) => db.Games.AsNoTracking().SingleAsync(game => game.Id == id, ct);

        try
        {
            await db.Database.MigrateAsync(ct);
            await scope.ServiceProvider.GetRequiredService<EventingDb>().Database.MigrateAsync(ct);
            var starts = await Task.WhenAll(Start("player"), Start("player"));
            var first = Assert.IsType<Guid>(starts[0]);
            Assert.Equal(first, starts[1]);
            Assert.Single(await db.Games.ToListAsync(ct));
            var original = await Read(first);
            Assert.Equal(clock.Now.AddMinutes(10), original.Deadline);
            await Finish(first, null, "void");

            var restored = (await Start("player"))!.Value;
            Assert.Equal(original.Restore().Snapshot().Board.Stock, (await Read(restored)).Restore().Snapshot().Board.Stock);
            await Finish(restored, 2008);
            var second = (await Start("player"))!.Value;
            var secondBoard = (await Read(second)).Restore().Snapshot().Board;
            Assert.NotEqual(original.Restore().Snapshot().Board.Stock, secondBoard.Stock);
            await Finish(second, 50);
            foreach (var score in new long[] { -10, 2050, 4 })
                await Finish((await Start("player"))!.Value, score);
            Assert.Null(await Start("player"));

            var tiedFirst = (await Start("tied"))!.Value;
            Assert.Equal(original.State, (await Read(tiedFirst)).State);
            await Finish(tiedFirst, 2050);
            var tiedSecond = (await Start("tied"))!.Value;
            Assert.Equal(secondBoard.Stock, (await Read(tiedSecond)).Restore().Snapshot().Board.Stock);
            await Finish(tiedSecond, 50);
            await Finish((await Start("third"))!.Value, 1200);
            var crossing = (await Start("crossing"))!.Value;
            clock.Now = Monday;
            Assert.Equal(crossing, await Start("crossing"));
            await Finish(crossing, 2020);

            var previous = await WeeklyStandings.ReadAsync(db, Monday.AddDays(-7), "player", 1, ct);
            Assert.Equal(new long[] { 1, 1, 3, 4 }, previous.Select(row => row.Rank));
            Assert.Equal(2050, Assert.Single(previous, row => row.OwnerId == "player").Score);

            clock.Now = Monday.AddMinutes(1);
            var reset = (await Start("player"))!.Value;
            Assert.Equal(Monday, (await db.Games.AsNoTracking().SingleAsync(game => game.Id == reset, ct)).RankedPeriodStart);
            await Finish(reset, 2000);
            Assert.Equal(2000, Assert.Single(await WeeklyStandings.ReadAsync(db, Monday, "player", 1, ct)).Score);
            var summary = await new SoloResultsReader(db).ReadRankedSummaryAsync("player", clock.Now, ct);
            Assert.Equal(new RankedSoloResult(2000, 1), summary.Weekly.Current);
            Assert.Equal(new RankedSoloResult(2050, 1), summary.Weekly.AllTime);
            var third = await new SoloResultsReader(db).ReadRankedSummaryAsync("third", clock.Now, ct);
            Assert.Null(third.Weekly.Current);
            Assert.Equal(new RankedSoloResult(1200, 4), third.Weekly.AllTime);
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
