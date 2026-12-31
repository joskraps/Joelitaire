using Microsoft.AspNetCore.Routing;
using System.Security.Claims;
using Joelitaire.Modules.Gameplay;
using Joelitaire.Foundations.Security;
using Joelitaire.Foundations.Web;

namespace Joelitaire.Modules.Race;

internal static class PlayerRaceEndpoints
{
    internal static void MapPlayerRaces(this WebApplication app)
    {
        var routes = app.MapGroup("/api/race/rooms/{id:guid}/match").WithTags("Player Exhibition")
            .RequireAuthorization().RequireAvailability<IGameModeAvailability>(modes => modes.Get(GameMode.SameDealRace).Playable);
        routes.MapPlayerMatch(ranked: false);
    }

    internal static void MapPlayerMatch(this RouteGroupBuilder routes, bool ranked)
    {
        routes.MapGet("/", (Guid id, ClaimsPrincipal identity, PlayerRaceStore store, CancellationToken ct) =>
            ReadAsync(id, identity, store, ct, ranked));
        routes.MapPost("/presence", (Guid id, ClaimsPrincipal identity, PlayerRaceStore store, CancellationToken ct) =>
            PresenceAsync(id, identity, store, ct, ranked));
        routes.MapPost("/actions", (Guid id, ClaimsPrincipal identity, BotMatchCommand command, PlayerRaceStore store, CancellationToken ct) =>
            ApplyAsync(id, identity, command, store, ct, ranked));
    }

    private static async Task<IResult> ReadAsync(Guid id, ClaimsPrincipal identity, PlayerRaceStore store, CancellationToken cancellation, bool ranked)
    {
        var view = await store.ReadAsync(PlayerSession.UserId(identity), id, cancellation, ranked);
        return view is null ? Results.NotFound() : Results.Ok(view);
    }

    private static async Task<IResult> PresenceAsync(Guid id, ClaimsPrincipal identity, PlayerRaceStore store, CancellationToken cancellation, bool ranked)
    {
        var (view, _) = await store.HandleAsync(PlayerSession.UserId(identity), id, null, cancellation, ranked);
        return view is null ? Results.NotFound() : Results.NoContent();
    }

    private static async Task<IResult> ApplyAsync(Guid id, ClaimsPrincipal identity, BotMatchCommand command, PlayerRaceStore store, CancellationToken cancellation, bool ranked)
    {
        using var measurement = GameTelemetry.MeasureCommand(RaceTelemetry.Mode(ranked), command.Action);
        if (command.CommandId == Guid.Empty)
        {
            measurement.Outcome = "invalid";
            return Results.BadRequest("A command ID is required.");
        }

        try
        {
            var (view, accepted) = await store.HandleAsync(PlayerSession.UserId(identity), id, command, cancellation, ranked, measurement);
            return view is null ? Results.NotFound() : accepted ? Results.Ok(view) : Results.Conflict(view);
        }
        catch (CommandIdReusedException)
        {
            measurement.Outcome = "id_reused";
            return Results.BadRequest("This command ID was already used for a different action.");
        }
    }
}
