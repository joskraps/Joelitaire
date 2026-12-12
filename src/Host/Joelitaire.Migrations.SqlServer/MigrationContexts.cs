using Joelitaire.Foundations.Eventing;
using Joelitaire.Modules.Accounts;
using Joelitaire.Modules.Race;
using Joelitaire.Modules.Solo;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Joelitaire.Migrations.SqlServer;

public static class MigrationContexts
{
    public static void AddMigrationContexts(this IServiceCollection services, IConfiguration configuration)
    {
        AccountsModule.AddPersistence(services, configuration);
        services.AddEventingPersistence(configuration);
        SoloModule.AddPersistence(services, configuration);
        RaceModule.AddPersistence(services, configuration);
    }

    public static IEnumerable<DbContext> Resolve(IServiceProvider services)
    {
        yield return services.GetRequiredService<AccountDb>();
        yield return services.GetRequiredService<EventingDb>();
        yield return services.GetRequiredService<SoloDb>();
        yield return services.GetRequiredService<RaceDb>();
    }
}
