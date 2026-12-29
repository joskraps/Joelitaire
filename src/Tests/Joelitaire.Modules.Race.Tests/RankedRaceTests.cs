using Joelitaire.Foundations.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Joelitaire.Modules.Race.Tests;

public sealed class RankedRaceTests
{
    private static readonly DateTimeOffset Monday = new(2026, 12, 14, 0, 0, 0, TimeSpan.Zero);

    [SqlServerTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Ranked_queue_and_ladder_are_durable(bool verifySettlement)
    {
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("JOELITAIRE_RACE_TEST_SQL"))
        {
            InitialCatalog = $"JoelitaireRankedTest_{Guid.NewGuid():N}",
        };
        var builder = WebApplication.CreateBuilder();
        builder.AddJoelitaireWeb();
        builder.Configuration["ConnectionStrings:joelitaire"] = connection.ConnectionString;
        RaceModule.AddPersistence(builder.Services, builder.Configuration);
        await using var app = builder.Build();
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RaceDb>();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(80));
        var ct = timeout.Token;
        var clock = new Clock { Now = Monday.AddMinutes(-10) };

        async Task<RankedQueueStatus> Change(string player, string action = "join", Guid? offer = null)
        {
            await using var request = app.Services.CreateAsyncScope();
            return await new RankedMatchmaking(request.ServiceProvider.GetRequiredService<RaceDb>(), clock)
                .ChangeAsync(new(player, action, offer), ct);
        }

        async Task<Guid> Pair(string a, string b)
        {
            await Change(a);
            var found = await Change(b);
            var offer = Assert.IsType<Guid>(found.OfferId);
            Assert.Equal(clock.Now.AddSeconds(30), found.ReadyUntil);
            var first = await Change(a, "accept", offer);
            Assert.True(first.Accepted);
            Assert.Null(first.MatchId);
            var second = await Change(b, "accept", offer);
            var id = Assert.IsType<Guid>(second.MatchId);
            Assert.Equal(id, (await Change(b, "accept", offer)).MatchId);
            return id;
        }

        PlayerRaceStore OpenStore() => new(app.Services.GetRequiredService<IServiceScopeFactory>(), clock,
            new PlayerRaceNotifications(app.Services.GetRequiredService<RealtimePublisher>()), app.Services.GetRequiredService<ILogger<PlayerRaceStore>>());

        var matches = OpenStore();

        async Task<DateTimeOffset> LoadScreens(Guid id, string a, string b)
        {
            var waiting = await matches.ReadAsync(a, id, ct, ranked: true);
            Assert.Null(waiting!.StartsAt);
            Assert.Null(waiting.Game);
            Assert.Null(waiting.Deadline);
            var earlyDraw = new BotMatchCommand(Guid.NewGuid(), "draw", 0, null, null, null);
            Assert.False((await matches.HandleAsync(a, id, earlyDraw, ct, ranked: true)).Accepted);
            Assert.Null((await matches.HandleAsync(a, id, null, ct, ranked: true)).View!.StartsAt);
            var scheduled = (await matches.HandleAsync(b, id, null, ct, ranked: true)).View!;
            var start = clock.Now.AddSeconds(3);
            Assert.Equal(start, scheduled.StartsAt);
            Assert.Null(scheduled.Game);
            Assert.Equal(start.AddMinutes(10), scheduled.Deadline);
            Assert.Equal(start, (await matches.HandleAsync(a, id, null, ct, ranked: true)).View!.StartsAt);
            return start;
        }

        async Task Settle(Guid id, string a, string b, string winner = "draw")
        {
            var left = await matches.ReadAsync(a, id, ct, ranked: true);
            var right = await matches.ReadAsync(b, id, ct, ranked: true);
            var concede = new BotMatchCommand(Guid.NewGuid(), "concede", left!.Game!.Version, null, null, null);
            Assert.True((await matches.HandleAsync(a, id, concede, ct, ranked: true)).Accepted);
            var finalCommand = concede with { CommandId = Guid.NewGuid(), ExpectedVersion = right!.Game!.Version };
            var finished = await matches.HandleAsync(b, id, finalCommand, ct, ranked: true);
            Assert.Equal(winner, finished.View!.Winner);
            var replay = await matches.HandleAsync(b, id, finalCommand, ct, ranked: true);
            Assert.True(replay.Accepted);
            Assert.Equal(System.Text.Json.JsonSerializer.Serialize(finished.View),
                System.Text.Json.JsonSerializer.Serialize(replay.View));
        }

        try
        {
            if (!verifySettlement)
            {
                await db.Database.MigrateAsync("20261218155823_AddFriendsAndGameInvites", ct);
                await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO [RankedRaceQueue] ([PlayerId], [JoinedAt], [Accepted]) VALUES ({"pre-migration"}, {clock.Now}, CAST(0 AS bit))", ct);
            }
            await db.Database.MigrateAsync(ct);
            if (!verifySettlement)
            {
                Assert.Equal("waiting", (await new RankedMatchmaking(db, clock).ReadAsync("pre-migration", ct)).Status);
                Assert.Null((await db.RankedQueue.AsNoTracking().SingleAsync(ct)).CooldownUntil);
                Assert.Equal("idle", (await Change("pre-migration", "leave")).Status);
                await Task.WhenAll(Change("first"), Change("first"));
                var position = await db.RankedQueue.Select(entry => entry.Position).SingleAsync(ct);
                var offer = (await Change("late")).OfferId;
                await Change("first", "accept", offer);
                clock.Now = clock.Now.AddSeconds(30);
                var queue = new RankedMatchmaking(db, clock);
                await queue.TickAsync(ct);
                Assert.Equal(position, await db.RankedQueue.AsNoTracking().Where(entry => entry.PlayerId == "first").Select(entry => entry.Position).SingleAsync(ct));
                Assert.Equal("waiting", (await queue.ReadAsync("first", ct)).Status);
                var timedOut = await queue.ReadAsync("late", ct);
                Assert.Equal("cooldown", timedOut.Status);
                Assert.Equal(clock.Now.AddSeconds(60), timedOut.RetryAt);
                Assert.Equal("cooldown", (await Change("late")).Status);
                Assert.Empty(await db.Rooms.ToListAsync(ct));
                var offered = await Change("replacement");
                var declined = await Change("replacement", "decline", offered.OfferId);
                Assert.Equal("cooldown", declined.Status);
                Assert.Equal(clock.Now.AddSeconds(60), declined.RetryAt);
                Assert.Equal("cooldown", (await Change("replacement", "leave")).Status);
                Assert.Equal("cooldown", (await Change("replacement", "accept", offered.OfferId)).Status);
                Assert.Equal("cooldown", (await Change("replacement")).Status);
                Assert.Equal(position, await db.RankedQueue.AsNoTracking().Where(entry => entry.PlayerId == "first").Select(entry => entry.Position).SingleAsync(ct));
                Assert.Equal("waiting", (await queue.ReadAsync("first", ct)).Status);

                clock.Now = clock.Now.AddSeconds(59);
                Assert.Equal("cooldown", (await Change("replacement")).Status);
                clock.Now = clock.Now.AddSeconds(1);
                Assert.Equal("idle", (await queue.ReadAsync("replacement", ct)).Status);
                var unrecoverable = await Pair("first", "replacement");
                await db.Rooms.Where(room => room.Id == unrecoverable).ExecuteUpdateAsync(
                    update => update.SetProperty(room => room.MatchState, "{"), ct);
                clock.Now = Monday;
                var week = DateOnly.FromDateTime(Monday.UtcDateTime.AddDays(-7));
                // This week has no standings rows, so it needs no identity lookups.
                var standings = new ReadRankedStandingsHandler(db, null!, clock);
                Assert.False((await standings.Handle(new("first", week, 1), ct)).IsFinal);

                await OpenStore().AdvanceAsync(ct, exhibition: false, ranked: true);

                var final = await standings.Handle(new("first", week, 1), ct);
                Assert.True(final.IsFinal);
                Assert.Empty(final.Standings);
                var history = new ReadRankedHistoryHandler(db);
                foreach (var player in new[] { "first", "replacement" })
                {
                    var entry = Assert.Single((await history.Handle(new(player, 1), ct)).Games);
                    Assert.Equal(unrecoverable, entry.Id);
                    Assert.Equal("void", entry.Result);
                    Assert.Null(entry.Score);
                }
                Assert.Empty((await history.Handle(new("outsider", 1), ct)).Games);

                var missingScreen = await Pair("slow", "ready");
                Assert.Null((await matches.HandleAsync("ready", missingScreen, null, ct, ranked: true)).View!.StartsAt);
                clock.Now = clock.Now.AddSeconds(30);
                await matches.AdvanceAsync(ct, exhibition: false, ranked: true);
                var voidedMatch = await matches.ReadAsync("slow", missingScreen, ct, ranked: true);
                Assert.Equal("void", voidedMatch!.Winner);
                Assert.Null(voidedMatch.Game);
                return;
            }

            var voided = new RaceRoom { HostId = "first", GuestId = "second", IsRanked = true, GuaranteedSolvable = true };
            voided.Begin(clock.Now);
            voided.VoidRankedMatch(clock.Now);
            db.Rooms.Add(voided);
            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();

            for (var round = 0; round < 3; round++)
            {
                var id = await Pair("first", "second");
                Assert.Null(await matches.ReadAsync("first", id, ct));
                Assert.Null(await matches.ReadAsync("outsider", id, ct, ranked: true));
                await LoadScreens(id, "first", "second");
                clock.Now = clock.Now.AddSeconds(4);
                if (round == 0)
                {
                    var winningRoom = await db.Rooms.SingleAsync(room => room.Id == id, ct);
                    var match = winningRoom.RestoreMatch();
                    var scoringHost = RaceRun.Restore(match.Host.Snapshot() with { Score = 100 }, 1);
                    winningRoom.SaveMatch(new(scoringHost, match.Guest, null, null), clock.Now);
                    await db.SaveChangesAsync(ct);
                    db.ChangeTracker.Clear();
                }
                await Settle(id, "first", "second", round == 0 ? "opponent" : "draw");
            }

            clock.Now = Monday.AddSeconds(-4);
            await Change("first");
            Assert.Equal("waiting", (await Change("second")).Status);
            // The oldest eligible player is paired with the third player despite the cap.
            var third = await Change("third");
            await Change("first", "accept", third.OfferId);
            var next = await Change("third", "accept", third.OfferId);
            var crossing = Assert.IsType<Guid>(next.MatchId);
            var startsAt = await LoadScreens(crossing, "first", "third");
            var room = await db.Rooms.AsNoTracking().SingleAsync(room => room.Id == crossing, ct);
            Assert.Equal("first", room.HostId);
            Assert.Equal("third", room.GuestId);
            clock.Now = Monday;
            // Persist both contacts at the boundary before rebuilding the store.
            var active = await db.Rooms.SingleAsync(room => room.Id == crossing, ct);
            active.Contact(true, clock.Now);
            active.Contact(false, clock.Now);
            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();

            var draw = new BotMatchCommand(Guid.NewGuid(), "draw", 0, null, null, null);
            var committed = await matches.HandleAsync("first", crossing, draw, ct, ranked: true);
            Assert.True(committed.Accepted);
            matches = OpenStore();
            var recovered = await matches.ReadAsync("first", crossing, ct, ranked: true);
            Assert.Equal(room.StartsAt, recovered!.StartsAt);
            Assert.Equal(committed.View!.Deadline, recovered.Deadline);
            Assert.Equal(startsAt.AddMinutes(10), recovered.Deadline);
            Assert.Equal(23, recovered.Game!.StockCount);
            Assert.Equal(1, recovered.Game.Version);
            Assert.True((await matches.HandleAsync("first", crossing, draw, ct, ranked: true)).Accepted);
            Assert.Equal(1, (await matches.ReadAsync("first", crossing, ct, ranked: true))!.Game!.Version);

            await Settle(crossing, "first", "third");
            var previous = await RankedStandings.ReadAsync(db, Monday.AddDays(-7), "first", 1, ct);
            Assert.Equal(6, Assert.Single(previous, row => row.PlayerId == "first").Points);
            Assert.Equal(2, Assert.Single(previous, row => row.PlayerId == "second").Points);
            Assert.Empty(await RankedStandings.ReadAsync(db, Monday, "first", 1, ct));
            Assert.Equal("ready", (await Change("first")).Status);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; }
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
