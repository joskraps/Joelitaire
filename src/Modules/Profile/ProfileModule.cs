using Joelitaire.Foundations.Web;

namespace Joelitaire.Modules.Profile;

public sealed class ProfileModule : IWebModule
{
    public void Add(WebApplicationBuilder builder) { }

    public void Map(WebApplication app)
    {
        var routes = app.MapGroup("/api/profile").WithTags("Profile").RequireAuthorization();
        routes.MapGet("", ReadProfileEndpoint.HandleAsync);
        routes.MapGet("/achievements", ReadAchievementsEndpoint.HandleAsync);
        routes.MapGet("/placement-awards", ReadPlacementAwardsEndpoint.HandleAsync);
        routes.MapGet("/solo-history", ReadSoloHistoryEndpoint.HandleAsync);
        routes.MapGet("/top-scores", ReadTopScoresEndpoint.HandleAsync);
    }
}
