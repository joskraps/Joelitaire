using System.Security.Claims;
using System.Text.Json;
using Joelitaire.Foundations.Security;
using Joelitaire.Modules.Gameplay;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Solo;

internal static class ExecuteActionEndpoint
{
    private const string StaleMessage = "The game has changed. Refresh before sending another action.";

    internal static Task<Results<Ok<SoloView>, NotFound, BadRequest<string>, Conflict<string>>> HandleAsync(
        Guid id, SoloCommand command, ClaimsPrincipal player, SoloDb database, TimeProvider time, CancellationToken cancellation) =>
        HandleInModeAsync(id, command, player, database, time, cancellation, weekly: false);

    internal static async Task<Results<Ok<SoloView>, NotFound, BadRequest<string>, Conflict<string>>> HandleInModeAsync(
        Guid id, SoloCommand command, ClaimsPrincipal player, SoloDb database, TimeProvider time, CancellationToken cancellation, bool weekly, bool daily = false)
    {
        using var measurement = GameTelemetry.MeasureCommand(SoloTelemetry.Mode(weekly, daily), command.Action);
        if (command.CommandId == Guid.Empty)
        {
            measurement.Outcome = "invalid";
            return TypedResults.BadRequest("A command ID is required.");
        }

        var owner = PlayerSession.UserId(player);
        var row = await database.Games.SingleOrDefaultAsync(game => game.Id == id && game.OwnerId == owner && (weekly || daily ? game.RankedPeriodStart != null && game.IsDaily == daily : game.RankedPeriodStart == null), cancellation);
        if (row is null)
        {
            measurement.Outcome = "not_found";
            return TypedResults.NotFound();
        }

        var request = JsonSerializer.Serialize(command);
        var receipt = await ReadReceiptAsync(database, id, command.CommandId, cancellation);
        if (receipt is not null)
            return Replay(receipt, request, measurement);

        if (command.ExpectedVersion != row.Version)
        {
            measurement.Outcome = "stale_version";
            return TypedResults.Conflict(StaleMessage);
        }

        var now = time.GetUtcNow();
        var game = row.Restore();
        var result = game.Execute(command, now);
        if (result.View is not { } view)
        {
            measurement.Outcome = "invalid";
            return TypedResults.BadRequest(result.Error!);
        }

        var wasActive = row.CompletedAt is null;
        row.Save(game, view, now);
        database.CommandReceipts.Add(new SoloCommandReceipt
        {
            GameId = id, CommandId = command.CommandId, Request = request, Response = JsonSerializer.Serialize(view),
        });
        try
        {
            await database.SaveChangesAsync(cancellation);
        }
        catch (DbUpdateException failure)
        {
            // A concurrent retry or a retried commit can find the winning receipt after rollback.
            receipt = await ReadReceiptAsync(database, id, command.CommandId, cancellation);
            if (receipt is not null)
                return Replay(receipt, request, measurement);
            if (failure is DbUpdateConcurrencyException)
            {
                measurement.Outcome = "stale_version";
                return TypedResults.Conflict(StaleMessage);
            }
            throw;
        }

        measurement.Outcome = view.TimedOut ? "expired" : "applied";
        if (wasActive) SoloTelemetry.RecordSettlement(row, time);
        return TypedResults.Ok(view);
    }

    private static Task<SoloCommandReceipt?> ReadReceiptAsync(SoloDb database, Guid id, Guid commandId,
        CancellationToken cancellation) => database.CommandReceipts.AsNoTracking()
        .SingleOrDefaultAsync(receipt => receipt.GameId == id && receipt.CommandId == commandId, cancellation);

    private static Results<Ok<SoloView>, NotFound, BadRequest<string>, Conflict<string>> Replay(
        SoloCommandReceipt receipt, string request, GameplayCommandMeasurement measurement)
    {
        if (receipt.Request != request)
        {
            measurement.Outcome = "id_reused";
            return TypedResults.BadRequest("This command ID was already used for a different action.");
        }
        var view = JsonSerializer.Deserialize<SoloView>(receipt.Response)!;
        measurement.Outcome = "replay";
        return TypedResults.Ok(view);
    }
}
