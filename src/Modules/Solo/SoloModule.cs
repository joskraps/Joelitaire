using Joelitaire.Foundations.Persistence;
using Joelitaire.Foundations.Web;
using Joelitaire.Foundations.Eventing;
using Joelitaire.Foundations.Eventing.Abstractions;

namespace Joelitaire.Modules.Solo;

public sealed class SoloModule : IWebModule
{
    public void Add(WebApplicationBuilder builder)
    {
        AddPersistence(builder.Services, builder.Configuration);
        builder.Services.AddScoped<IAccountDataDeletion, SoloAccountDeletion>();
        builder.Services.AddHostedService<SoloExpiryWorker>();
        builder.Services.AddEvent<SoloCompleted>("solo.completed.v1");
        builder.Services.AddScoped<IIntegrationEventHandler<SoloCompleted>, NotifySoloCompletion>();
        builder.Services.AddScoped<IIntegrationEventHandler<SoloCompleted>, AwardSoloBadges>();
        builder.Services.AddScoped<SoloAchievements>();
        builder.Services.AddScoped<SoloPlacementAwards>();
        builder.Services.AddScoped<ChallengeRuns>();
        builder.Services.AddScoped(services => new SoloResultsReader(services.GetRequiredService<SoloDb>()));
    }

    public void Map(WebApplication app)
    {
        app.MapSoloGames();
        app.MapWeeklySolo();
        app.MapDailySolo();
        app.MapSoloChallenges();
    }

    public static void AddPersistence(IServiceCollection services, IConfiguration configuration) =>
        services.AddJoelitaireSql<SoloDb>(configuration, "__SoloMigrationsHistory");
}
