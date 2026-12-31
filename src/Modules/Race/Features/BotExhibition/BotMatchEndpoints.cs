using System.Security.Claims;
using Joelitaire.Modules.Gameplay;
using Joelitaire.Foundations.Security;
using Joelitaire.Foundations.Web;

namespace Joelitaire.Modules.Race;

internal static class BotMatchEndpoints
{
    internal static void MapBotMatches(this WebApplication app)
    {
        var matches = app.MapGroup("/api/race/bot").WithTags("Bot Exhibition").RequireAuthorization()
            .RequireAvailability<IGameModeAvailability>(modes => modes.Get(GameMode.SameDealRace).Playable);
        matches.MapPost("/", StartAsync);
        matches.MapGet("/active", ReadActiveAsync);
        matches.MapGet("/{id:guid}", ReadAsync);
        matches.MapPost("/{id:guid}/actions", ApplyAsync);
    }

    private static async Task<IResult> StartAsync(StartBotMatch settings, ClaimsPrincipal identity,
        BotMatchStore matches, CancellationToken ct)
    {
        if (settings.DrawCount is not (1 or 3) || settings.CountdownMinutes is < 1 or > 30 ||
            settings.GetDifficulty() is not { } difficulty)
            return Results.BadRequest("Choose a supported draw setting, timer, and bot difficulty.");

        var view = await matches.StartAsync(PlayerSession.UserId(identity), settings, difficulty, ct);
        return Results.Created($"/api/race/bot/{view.Id}", view);
    }

    private static async Task<IResult> ReadActiveAsync(ClaimsPrincipal identity, BotMatchStore matches, CancellationToken ct) =>
        await matches.ReadAsync(PlayerSession.UserId(identity), null, ct) is { } view
            ? Results.Ok(new { id = (Guid?)view.Id }) : Results.Ok(new { id = (Guid?)null });

    private static async Task<IResult> ReadAsync(Guid id, ClaimsPrincipal identity, BotMatchStore matches, CancellationToken ct) =>
        await matches.ReadAsync(PlayerSession.UserId(identity), id, ct) is { } view ? Results.Ok(view) : Results.NotFound();

    private static async Task<IResult> ApplyAsync(Guid id, BotMatchCommand command, ClaimsPrincipal identity,
        BotMatchStore matches, RealtimePublisher realtime, CancellationToken ct)
    {
        using var measurement = GameTelemetry.MeasureCommand("bot_exhibition", command.Action);
        if (command.CommandId == Guid.Empty)
        {
            measurement.Outcome = "invalid";
            return Results.BadRequest("A command ID is required.");
        }

        try
        {
            var owner = PlayerSession.UserId(identity);
            var (view, accepted, replay) = await matches.ApplyAsync(owner, id, command, ct, measurement);
            if (view is null)
            {
                measurement.Outcome = "not_found";
                return Results.NotFound();
            }
    
            if (!replay)
                await realtime.PublishAsync(owner, new(Guid.NewGuid(), "race.bot", view), CancellationToken.None);
            return accepted ? Results.Ok(view) : Results.Conflict(view);
        }
        catch (CommandIdReusedException)
        {
            measurement.Outcome = "id_reused";
            return Results.BadRequest("This command ID was already used for a different action.");
        }
    }
}
