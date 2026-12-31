using Joelitaire.Modules.Gameplay;
using Joelitaire.Foundations.Web;

namespace Joelitaire.Modules.Solo;

public static class SoloEndpoints
{
    public static void MapSoloGames(this WebApplication app)
    {
        var routes = app.MapGroup("/api/solo").WithTags("Solo").RequireAuthorization().RequireAvailability<IGameModeAvailability>(modes => modes.Get(GameMode.Solo).Playable);
        routes.MapPost("/", CreateGameEndpoint.HandleAsync);
        routes.MapGet("/{id:guid}", ReadGameEndpoint.HandleAsync);
        routes.MapPost("/{id:guid}/actions", ExecuteActionEndpoint.HandleAsync);
    }
}
