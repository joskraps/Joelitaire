using System.Data;
using System.Text.Json;
using Joelitaire.Foundations.Web;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

internal sealed class CoopStore(RaceDb db, TimeProvider clock, RealtimePublisher realtime)
{
    internal async Task<CoopView> CreateAsync(string owner, CancellationToken ct, bool competitive = false)
    {
        var room = new CoopRoom { HostId = owner, Competitive = competitive };
        db.CoopRooms.Add(room);
        await db.SaveChangesAsync(ct);
        return CoopView.Read(room, owner, clock.GetUtcNow());
    }

    internal Task<List<Guid>> ActiveAsync(string owner, CancellationToken ct, bool competitive = false) =>
        db.CoopRooms.AsNoTracking().Where(room => room.Competitive == competitive && room.CompletedAt == null &&
            (room.HostId == owner || room.GuestId == owner)).OrderByDescending(room => room.TurnStartedAt)
            .Select(room => room.Id).Take(50).ToListAsync(ct);

    internal async Task<IResult> ReadAsync(Guid id, string owner, CancellationToken ct, bool competitive = false)
    {
        var room = await db.CoopRooms.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id && row.Competitive == competitive &&
            (row.HostId == owner || row.GuestId == owner), ct);
        return room is null ? Results.NotFound() : Results.Ok(CoopView.Read(room, owner, clock.GetUtcNow()));
    }

    internal Task<IResult> JoinAsync(Guid id, string owner, CancellationToken ct, bool competitive = false) =>
        ChangeAsync(id, (room, now) =>
        {
            if (!room.HasPlayer(owner))
            {
                if (room.Status != "lobby" || room.GuestId is not null)
                    return Task.FromResult(Results.Conflict("Room unavailable."));
                room.GuestId = owner;
                room.Version++;
            }
            return Task.FromResult(Results.Ok(CoopView.Read(room, owner, now)));
        }, ct, competitive);

    internal Task<IResult> PresenceAsync(Guid id, string owner, CancellationToken ct, bool competitive = false) =>
        ChangeAsync(id, (room, now) =>
        {
            if (!room.HasPlayer(owner)) return Task.FromResult(Results.NotFound());
            room.Advance(now);
            room.Contact(room.HostId == owner, now);
            return Task.FromResult(Results.Ok(CoopView.Read(room, owner, now)));
        }, ct, competitive);

    internal Task<IResult> ActAsync(Guid id, string owner, CoopCommand command, CancellationToken ct, bool competitive = false) =>
        ChangeAsync(id, async (room, now) =>
        {
            if (!room.HasPlayer(owner)) return Results.NotFound();
            if (command.CommandId == Guid.Empty) return Results.BadRequest("A command ID is required.");
            var request = JsonSerializer.Serialize(command);
            var receipt = await db.CommandReceipts.AsNoTracking().SingleOrDefaultAsync(row =>
                row.MatchId == id && row.PlayerId == owner && row.CommandId == command.CommandId, ct);
            if (receipt is not null)
                return receipt.Request == request
                    ? Results.Ok(JsonSerializer.Deserialize<CoopView>(receipt.Response))
                    : Results.BadRequest("Command ID already used.");

            room.Advance(now);
            // An arriving action also confirms presence, but an expired turn stays expired.
            room.Contact(room.HostId == owner, now);
            // Seat-specific choices can be made concurrently without using either player's turn.
            var independentChoice = (room.Status == "lobby" && command.Action is "ready" or "unready") ||
                (room.Status == "playing" && command.Action is "concede" or "withdraw");
            if (room.Version != command.ExpectedVersion &&
                (!independentChoice || command.ExpectedVersion > room.Version))
                return Results.Conflict(CoopView.Read(room, owner, now));
            if (!room.Apply(owner, command, now))
                return Results.BadRequest("That action is not allowed.");

            var view = CoopView.Read(room, owner, now);
            db.CommandReceipts.Add(new RaceCommandReceipt
            {
                MatchId = id, PlayerId = owner, CommandId = command.CommandId,
                Request = request, Response = JsonSerializer.Serialize(view),
            });
            return Results.Ok(view);
        }, ct, competitive);

    internal async Task AdvanceDueAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var ids = await db.CoopRooms.AsNoTracking().Where(room => room.NextCheckAt <= now)
            .OrderBy(room => room.NextCheckAt).Select(room => room.Id).Take(50).ToListAsync(ct);
        foreach (var id in ids)
            await ChangeAsync(id, (room, at) =>
            {
                room.Advance(at);
                return Task.FromResult(Results.NoContent());
            }, ct);
    }

    private async Task<IResult> ChangeAsync(Guid id, Func<CoopRoom, DateTimeOffset, Task<IResult>> change, CancellationToken ct, bool? competitive = null)
    {
        var (result, changed) = await db.Database.CreateExecutionStrategy().ExecuteAsync(async cancellation =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellation);
            var room = await db.CoopRooms.FromSqlInterpolated($"""
                SELECT * FROM [CoopRooms] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {id}
                """).SingleOrDefaultAsync(cancellation);
            if (room is null || (competitive.HasValue && room.Competitive != competitive.Value))
                return (Results.NotFound(), (CoopRoom?)null);

            var version = room.Version;
            var result = await change(room, clock.GetUtcNow());
            await db.SaveChangesAsync(cancellation);
            await transaction.CommitAsync(cancellation);
            return (result, room.Version == version ? null : room);
        }, ct);

        if (changed is not null)
        {
            var message = new RealtimeMessage(Guid.NewGuid(), "coop.changed", new { changed.Id, changed.Version });
            await realtime.PublishAsync(changed.HostId, message, ct);
            if (changed.GuestId is { } guest)
                await realtime.PublishAsync(guest, message, ct);
        }
        return result;
    }
}
