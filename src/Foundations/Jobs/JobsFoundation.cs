using Hangfire;
using Hangfire.SqlServer;
using Microsoft.AspNetCore.Builder;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

namespace Joelitaire.Foundations.Jobs;

public static class JobsFoundation
{
    public const string Instrumentation = "Joelitaire.Jobs";

    private const string Schema = "HangFire";

    public static void PrepareSchema(SqlConnection connection) => SqlServerObjectsInstaller.Install(connection, Schema);

    public static void AddJoelitaireJobs(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHangfire(options => options
            .UseSqlServerStorage(configuration.GetConnectionString("joelitaire"), new SqlServerStorageOptions
            {
                SqlClientFactory = SqlClientFactory.Instance,
                SchemaName = Schema,
                PrepareSchemaIfNecessary = false
            })
            .UseFilter(new JobTelemetry()));
        services.AddHangfireServer();
        services.AddScoped<IJobScheduler, HangfireScheduler>();
        services.AddHealthChecks().AddCheck<JobsHealth>("jobs");
    }

    public static void MapJoelitaireJobs(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
            app.UseHangfireDashboard("/jobs");
    }
}
