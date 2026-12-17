using Joelitaire.Foundations.Persistence;
using Joelitaire.Foundations.Web;
using Microsoft.Extensions.Configuration;

namespace Joelitaire.Modules.Race;

public sealed class RaceModule : IWebModule
{
    public void Add(WebApplicationBuilder builder)
    {
        AddPersistence(builder.Services, builder.Configuration);

        builder.Services.AddScoped(services => new RaceResultsReader(services.GetRequiredService<RaceDb>()));
        builder.Services.AddScoped<RaceAchievements>();
        builder.Services.AddScoped<RacePlacementAwards>();
        builder.Services.AddMemoryCache();
        builder.Services.AddScoped<RankedMatchmaking>();
        builder.Services.AddHostedService<RankedQueueWorker>();
        builder.Services.AddSingleton<BotMatchStore>();
        builder.Services.AddHostedService<BotMatchWorker>();
        builder.Services.AddSingleton<PlayerRaceStore>();
        builder.Services.AddHostedService<PlayerRaceWorker>();
    }

    public void Map(WebApplication app)
    {
        app.MapRaceLobby();
        app.MapPlayerRaces();
        app.MapRankedRaces();
        app.MapBotMatches();
        app.MapBotResults();
        app.MapPlayerResults();
    }

    public static void AddPersistence(IServiceCollection services, IConfiguration configuration) =>
        services.AddJoelitaireSql<RaceDb>(configuration, "__RaceMigrationsHistory");
}
