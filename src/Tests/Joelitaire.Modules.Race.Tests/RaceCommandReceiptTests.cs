using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using Joelitaire.Foundations.Web;
using Joelitaire.Modules.Gameplay;
using Microsoft.AspNetCore.Builder;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Joelitaire.Modules.Race.Tests;

public sealed class RaceCommandReceiptTests
{
    [SqlServerTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Reconnecting_and_retrying_a_committed_move_applies_it_once(bool human)
    {
        var connection = Environment.GetEnvironmentVariable("JOELITAIRE_RACE_TEST_SQL");

        var isolated = new SqlConnectionStringBuilder(connection)
        {
            InitialCatalog = $"JoelitaireRaceTest_{Guid.NewGuid():N}",
        };
        var builder = WebApplication.CreateBuilder();
        builder.AddJoelitaireWeb();
        builder.Configuration["ConnectionStrings:joelitaire"] = isolated.ConnectionString;
        RaceModule.AddPersistence(builder.Services, builder.Configuration);
        await using var app = builder.Build();
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RaceDb>();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        var ct = timeout.Token;
        var clock = new RaceClock();
        var scopes = app.Services.GetRequiredService<IServiceScopeFactory>();
        const string player = "player";
        var command = new BotMatchCommand(Guid.NewGuid(), "draw", 0, null, null, null);
        var mode = human ? "player_exhibition" : "bot_exhibition";
        var outcomes = new ConcurrentQueue<string>();
        using var listener = new MeterListener
        {
            InstrumentPublished = (instrument, registered) =>
            {
                if (instrument.Name == "joelitaire.game.commands")
                    registered.EnableMeasurementEvents(instrument);
            }
        };
        listener.SetMeasurementEventCallback<long>((_, _, tags, _) =>
        {
            string? observedMode = null;
            string? outcome = null;
            foreach (var tag in tags)
            {
                if (tag.Key == "mode") observedMode = (string?)tag.Value;
                if (tag.Key == "outcome") outcome = (string?)tag.Value;
            }
            if (observedMode == mode && outcome is not null) outcomes.Enqueue(outcome);
        });
        listener.Start();

        async Task<T> Observe<T>(Func<GameplayCommandMeasurement, Task<T>> send)
        {
            using var measurement = GameTelemetry.MeasureCommand(mode, command.Action);
            return await send(measurement);
        }

        try
        {
            await db.Database.MigrateAsync(ct);
            if (human)
            {
                var room = new RaceRoom { HostId = player, GuestId = "opponent" };
                room.Begin(clock.Now);
                db.Rooms.Add(room);
                await db.SaveChangesAsync(ct);
                clock.Now = clock.Now.AddSeconds(4);
                PlayerRaceStore Open() => new(scopes, clock, new PlayerRaceNotifications(app.Services.GetRequiredService<RealtimePublisher>()),
                    app.Services.GetRequiredService<ILogger<PlayerRaceStore>>());

                var first = await Observe(metric => Open().HandleAsync(player, room.Id, command, ct, measurement: metric));
                Assert.True(first.Accepted);
                var reopened = Open();
                var snapshot = await reopened.ReadAsync(player, room.Id, ct);
                Assert.Equal(23, snapshot!.Game!.StockCount);
                var retry = await Observe(metric => reopened.HandleAsync(player, room.Id, command, ct, measurement: metric));
                Assert.True(retry.Accepted);
                Assert.Equal(first.View!.Revision, retry.View!.Revision);
                await Assert.ThrowsAsync<CommandIdReusedException>(
                    () => reopened.HandleAsync(player, room.Id, command with { Action = "concede" }, ct));
                Assert.False((await reopened.HandleAsync(player, room.Id, command with { CommandId = Guid.NewGuid() }, ct)).Accepted);
                Assert.Equal(1, (await reopened.ReadAsync(player, room.Id, ct))!.Game!.Version);
                Assert.Equal(0, (await reopened.ReadAsync("opponent", room.Id, ct))!.Game!.Version);
                var hostConcession = command with { CommandId = Guid.NewGuid(), Action = "concede", ExpectedVersion = 1 };
                Assert.True((await reopened.HandleAsync(player, room.Id, hostConcession, ct)).Accepted);
                var finalCommand = command with { CommandId = Guid.NewGuid(), Action = "concede" };
                var final = await reopened.HandleAsync("opponent", room.Id, finalCommand, ct);
                var finalRetry = await Open().HandleAsync("opponent", room.Id, finalCommand, ct);
                Assert.True(finalRetry.Accepted);
                Assert.Equal("draw", final.View!.Winner);
                Assert.Equal(final.View.Revision, finalRetry.View!.Revision);
                Assert.Equal("draw", finalRetry.View.Winner);
            }
            else
            {
                BotMatchStore Open() => new(scopes, clock);
                var start = await Open().StartAsync(player, new(1, null, "relaxed"), BotDifficulty.Relaxed, ct);
                clock.Now = clock.Now.AddSeconds(4);
                var first = await Observe(metric => Open().ApplyAsync(player, start.Id, command, ct, metric));
                Assert.True(first.Accepted);
                var reopened = Open();
                Assert.Equal(23, (await reopened.ReadAsync(player, start.Id, ct))!.Game!.StockCount);
                var retry = await Observe(metric => reopened.ApplyAsync(player, start.Id, command, ct, metric));
                Assert.True(retry.Replay);
                Assert.Equal(first.View!.Revision, retry.View!.Revision);
                await Assert.ThrowsAsync<CommandIdReusedException>(
                    () => reopened.ApplyAsync(player, start.Id, command with { Action = "concede" }, ct));
                Assert.False((await reopened.ApplyAsync(player, start.Id, command with { CommandId = Guid.NewGuid() }, ct)).Accepted);
                Assert.Equal(1, (await reopened.ReadAsync(player, start.Id, ct))!.Game!.Version);
                // Start from a bot that has conceded so the next action settles the match immediately.
                var row = await db.BotMatches.SingleAsync(item => item.Id == start.Id, ct);
                var match = row.Restore();
                match.Bot.End("conceded", clock.Now);
                row.Save(match, BotMatchView.Read(row.Id, row.DrawCount, match, clock.Now));
                await db.SaveChangesAsync(ct);

                var finalCommand = command with { CommandId = Guid.NewGuid(), Action = "concede", ExpectedVersion = 1 };
                var final = await reopened.ApplyAsync(player, start.Id, finalCommand, ct);
                var finalRetry = await Open().ApplyAsync(player, start.Id, finalCommand, ct);
                Assert.True(finalRetry.Replay);
                Assert.Equal("draw", final.View!.Winner);
                Assert.Equal(final.View.Revision, finalRetry.View!.Revision);
                Assert.Equal("draw", finalRetry.View.Winner);
            }

            Assert.Equal(human ? 3 : 2, await db.CommandReceipts.CountAsync(ct));
            Assert.Equal(new[] { "applied", "replay" }, outcomes.ToArray());
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private sealed class RaceClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }
}

internal sealed class SqlServerTheoryAttribute : TheoryAttribute
{
    public SqlServerTheoryAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("JOELITAIRE_RACE_TEST_SQL")))
            Skip = "Set JOELITAIRE_RACE_TEST_SQL to a SQL Server connection with disposable database permissions.";
    }
}
