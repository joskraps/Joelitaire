using Joelitaire.Foundations.Persistence;
using Joelitaire.Foundations.Web;
using Microsoft.Extensions.Configuration;

namespace Joelitaire.Modules.Race;

public sealed class RaceModule : IWebModule
{
    public void Add(WebApplicationBuilder builder)
    {
        builder.Services.AddRaceRateLimits();
        AddPersistence(builder.Services, builder.Configuration);

        builder.Services.AddScoped<IAccountDataDeletion, RaceAccountDeletion>();
        builder.Services.AddScoped(services => new RaceResultsReader(services.GetRequiredService<RaceDb>()));
        builder.Services.AddScoped<RaceAchievements>();
        builder.Services.AddScoped<RacePlacementAwards>();
        builder.Services.AddScoped<CoopStore>();
        builder.Services.AddScoped<FriendshipStore>();
        builder.Services.AddScoped<GameInvitationStore>();
        builder.Services.AddScoped<SocialOverviewReader>();
        builder.Services.AddScoped<SocialPresenceStore>();
        builder.Services.AddScoped<SocialGameModes>();
        builder.Services.AddScoped<SocialRelationshipTransaction>();
        builder.Services.AddHostedService<SocialRetentionWorker>();
        builder.Services.AddHostedService<CoopWorker>();
        builder.Services.AddMemoryCache();
        builder.Services.AddScoped<RankedMatchmaking>();
        builder.Services.AddHostedService<RankedQueueWorker>();
        builder.Services.AddSingleton<BotMatchStore>();
        builder.Services.AddHostedService<BotMatchWorker>();
        builder.Services.AddSingleton<PlayerRaceNotifications>();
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
        app.MapPrivateCoop();
        app.MapSocial();
    }

    public static void AddPersistence(IServiceCollection services, IConfiguration configuration) =>
        services.AddJoelitaireSql<RaceDb>(configuration, "__RaceMigrationsHistory");
}
