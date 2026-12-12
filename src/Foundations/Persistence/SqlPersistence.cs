using Joelitaire.Foundations.Eventing.Abstractions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Joelitaire.Foundations.Persistence;

public static class SqlPersistence
{
    public const string MigrationsAssembly = "Joelitaire.Migrations.SqlServer";

    public static IServiceCollection AddJoelitaireSql<TContext>(
        this IServiceCollection services, IConfiguration configuration, string? migrationHistory = null)
        where TContext : DbContext =>
        services.AddDbContext<TContext>((provider, options) => options
            .UseJoelitaireSql(configuration, migrationHistory)
            .AddInterceptors(provider.GetService<AuditInterceptor>() is { } audit ? [audit] : [])
            .AddInterceptors(provider.GetService<IOutboxWriter>() is { } writer ? [new DomainEventsInterceptor(writer)] : []));

    public static DbContextOptionsBuilder UseJoelitaireSql(
        this DbContextOptionsBuilder options, IConfiguration configuration, string? migrationHistory = null,
        bool retryOnFailure = true) =>
        options.UseSqlServer(configuration.GetConnectionString("joelitaire"), sql =>
        {
            if (retryOnFailure) sql.EnableRetryOnFailure();
            sql.MigrationsAssembly(configuration["DatabaseOptions:MigrationsAssembly"] ?? MigrationsAssembly);
            if (migrationHistory is not null) sql.MigrationsHistoryTable(migrationHistory);
        });

    public static void AddJoelitairePersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var value = configuration.GetConnectionString("joelitaire");
        if (string.IsNullOrWhiteSpace(value) || string.IsNullOrWhiteSpace(new SqlConnectionStringBuilder(value).DataSource))
            throw new InvalidOperationException("Configure a SQL Server connection string named joelitaire.");
        services.AddScoped<AuditInterceptor>();
    }

}
