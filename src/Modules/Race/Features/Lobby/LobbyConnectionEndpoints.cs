using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Routing;
using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Joelitaire.Foundations.Web;
using Microsoft.Extensions.Caching.Memory;

namespace Joelitaire.Modules.Race;

internal static class LobbyConnectionEndpoints
{
    internal static void MapLobbyConnection(this RouteGroupBuilder rooms)
    {
        rooms.MapGet("/{id:guid}/connection", ProbeAsync);
        rooms.MapPost("/{id:guid}/connection", ReportAsync);
    }

    private static async Task<IResult> ProbeAsync(Guid id, ClaimsPrincipal identity, RaceDb db, CancellationToken ct)
    {
        var room = await db.Rooms.SingleOrDefaultAsync(room => room.Id == id && !room.IsRanked, ct);
        return room is not null && room.HasPlayer(PlayerSession.UserId(identity)) && room.StartsAt is null
            ? Results.NoContent() : Results.NotFound();
    }

    private static async Task<IResult> ReportAsync(Guid id, int milliseconds, ClaimsPrincipal identity, RaceDb db,
        IMemoryCache cache, RealtimePublisher realtime, CancellationToken ct)
    {
        var player = PlayerSession.UserId(identity);
        var room = await db.Rooms.SingleOrDefaultAsync(room => room.Id == id && !room.IsRanked, ct);
        if (room is null || !room.HasPlayer(player) || room.StartsAt is not null)
            return Results.NotFound();
        if (milliseconds is < 0 or > 60_000)
            return Results.BadRequest();

        cache.Set((id, player), milliseconds, TimeSpan.FromSeconds(15));
        var view = new LobbyConnectionView(id, Read(cache, id, room.HostId), Read(cache, id, room.GuestId));
        await realtime.PublishAsync(room.HostId, new(Guid.NewGuid(), "race.connection", view), CancellationToken.None);
        if (room.GuestId is { } guest)
            await realtime.PublishAsync(guest, new(Guid.NewGuid(), "race.connection", view), CancellationToken.None);
        return Results.Ok(view);
    }

    private static int? Read(IMemoryCache cache, Guid id, string? player) =>
        player is not null && cache.TryGetValue<int>((id, player), out var milliseconds) ? milliseconds : null;
}
