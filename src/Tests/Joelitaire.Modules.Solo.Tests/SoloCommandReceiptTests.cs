using Joelitaire.Modules.Gameplay;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using System.Security.Claims;
using System.Text.Json;
using Joelitaire.Foundations.Eventing;
using Joelitaire.Foundations.Shared;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Joelitaire.Modules.Solo.Tests;

public sealed class SoloCommandReceiptTests
{
    [SqlServerFact]
    public async Task Concurrent_retries_and_reconnect_replay_the_original_response_and_completion_once()
    {
        var isolated = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("JOELITAIRE_SOLO_TEST_SQL"))
        {
            InitialCatalog = $"JoelitaireSoloTest_{Guid.NewGuid():N}",
        };
        var builder = WebApplication.CreateBuilder();
        builder.Configuration["ConnectionStrings:joelitaire"] = isolated.ConnectionString;
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddJoelitaireEventing(builder.Configuration);
        new SoloModule().Add(builder);
        await using var app = builder.Build();
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SoloDb>();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        var ct = timeout.Token;
        var time = TimeProvider.System;
        var player = Principal("player");
        var draw = new SoloCommand(Guid.NewGuid(), "draw", 0, null, null, null);

        try
        {
            await db.Database.MigrateAsync(ct);
            await scope.ServiceProvider.GetRequiredService<EventingDb>().Database.MigrateAsync(ct);
            var created = await new CreateGameHandler(db, time).Handle(new("player", 1, null), ct);
            var id = created.Id;

            async Task<object> Submit(SoloCommand command, ClaimsPrincipal? identity = null, Guid? gameId = null)
            {
                await using var request = app.Services.CreateAsyncScope();
                var requestDb = request.ServiceProvider.GetRequiredService<SoloDb>();
                return (await ExecuteActionEndpoint.HandleAsync(gameId ?? id, command, identity ?? player, requestDb, time, ct)).Result;
            }

            var responses = await Task.WhenAll(Submit(draw), Submit(draw));
            var original = Assert.IsType<Ok<SoloView>>(responses[0]).Value!;
            Assert.Equal(23, original.StockCount);
            Assert.Equal(1, original.Version);
            Assert.Equal(JsonSerializer.Serialize(original),
                JsonSerializer.Serialize(Assert.IsType<Ok<SoloView>>(responses[1]).Value));
            Assert.IsType<NotFound>(await Submit(draw, Principal("other-player")));
            Assert.IsType<Conflict<string>>(await Submit(draw with { CommandId = Guid.NewGuid() }));
            Assert.IsType<BadRequest<string>>(await Submit(draw with { Action = "concede" }));

            var concede = new SoloCommand(Guid.NewGuid(), "concede", 1, null, null, null);
            var completed = Assert.IsType<Ok<SoloView>>(await Submit(concede)).Value!;
            Assert.Equal("lost", completed.Outcome);
            Assert.Equal(JsonSerializer.Serialize(completed),
                JsonSerializer.Serialize(Assert.IsType<Ok<SoloView>>(await Submit(concede)).Value));
            Assert.Equal(JsonSerializer.Serialize(original),
                JsonSerializer.Serialize(Assert.IsType<Ok<SoloView>>(await Submit(draw)).Value));

            Assert.Equal(2, await db.CommandReceipts.CountAsync(ct));
            Assert.Equal(2, await db.Games.Where(game => game.Id == id).Select(game => game.Version).SingleAsync(ct));
            Assert.Equal(1, await db.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM [EventOutbox]").SingleAsync(ct));
            var active = await new CreateGameHandler(db, time).Handle(new("player", 1, null), ct);
            var activeRow = await db.Games.SingleAsync(game => game.Id == active.Id, ct);
            var activeGame = activeRow.Restore();
            var activeDraw = activeGame.Execute(draw, time.GetUtcNow()).View!;
            activeRow.Save(activeGame, activeDraw, time.GetUtcNow());
            await db.SaveChangesAsync(ct);

            var previous = (await db.Database.GetAppliedMigrationsAsync(ct)).Single(id => id.EndsWith("_AddSoloCommandReceipts", StringComparison.Ordinal));
            await db.GetService<IMigrator>().MigrateAsync(previous, ct);
            await db.Database.MigrateAsync(ct);
            db.ChangeTracker.Clear();

            var historical = await db.Games.SingleAsync(game => game.Id == id, ct);
            Assert.Null(historical.Score);
            Assert.Null(historical.Restore().Read(time.GetUtcNow()).Score);
            Assert.Equal("lost", historical.Outcome);
            Assert.NotNull(historical.CompletedAt);
            Assert.Null(Assert.IsType<Ok<SoloView>>(await Submit(concede)).Value!.Score);
            var kept = await db.Games.SingleAsync(game => game.Id == active.Id, ct);
            Assert.True(kept.StartedBeforeScoringCutover);
            Assert.True(kept.Restore().Read(time.GetUtcNow()).CanUndo);
            Assert.Equal(activeDraw.Score, kept.Score);
            var board = new KlondikeBoard();
            foreach (var suit in Enum.GetValues<Suit>())
            {
                var limit = suit == Suit.Clubs ? 12 : 13;
                board.Foundations[(int)suit].AddRange(
                    Enumerable.Range(1, limit).Select(rank => new Card(suit, rank, true)));
            }
            board.Waste.Add(new Card(Suit.Clubs, 13, true));
            var finishable = new SoloRecord
            {
                Id = Guid.NewGuid(), OwnerId = "player", Outcome = "inProgress", Score = 0,
                State = JsonSerializer.Serialize(new SoloState(board.Snapshot(), [], [], 0)),
            };
            db.Games.Add(finishable);
            await db.SaveChangesAsync(ct);

            var finish = new SoloCommand(Guid.NewGuid(), "move", 0, new("waste", null), new("foundation", 0), 1);
            var won = Assert.IsType<Ok<SoloView>>(await Submit(finish, gameId: finishable.Id)).Value!;
            var wonRetry = Assert.IsType<Ok<SoloView>>(await Submit(finish, gameId: finishable.Id)).Value!;
            Assert.Equal("won", won.Outcome);
            Assert.Equal(2010, won.Score);
            Assert.Equal(JsonSerializer.Serialize(won), JsonSerializer.Serialize(wonRetry));
            Assert.Equal(2010, await db.Games.Where(game => game.Id == finishable.Id).Select(game => game.Score).SingleAsync(ct));
            Assert.Equal(2, await db.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM [EventOutbox]").SingleAsync(ct));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private static ClaimsPrincipal Principal(string id) =>
        new(new ClaimsIdentity([new Claim(PlayerClaims.Subject, id)], "test"));
}

internal sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("JOELITAIRE_SOLO_TEST_SQL")))
            Skip = "Set JOELITAIRE_SOLO_TEST_SQL to a SQL Server connection with disposable database permissions.";
    }
}
