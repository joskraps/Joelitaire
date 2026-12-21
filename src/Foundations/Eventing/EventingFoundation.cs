using Joelitaire.Foundations.Core;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Joelitaire.Foundations.Eventing.Abstractions;
using Joelitaire.Foundations.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Joelitaire.Foundations.Eventing;

public static class EventingFoundation
{
    public const string Instrumentation = "Joelitaire.Eventing";

    public static void AddJoelitaireEventing(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddEventingPersistence(configuration);
        services.TryAddSingleton<AccountDeletionBarrier>();
        services.AddScoped<IAccountDataDeletion, EventingAccountDeletion>();
        services.AddSingleton<IEventSerializer, JsonEventSerializer>();
        services.AddScoped<IOutboxWriter, EfOutboxWriter>();
        services.AddScoped<IEventBus, LocalEventBus>();
        services.AddScoped<OutboxDispatcher>();
        services.AddHostedService<OutboxDispatcherHostedService>();
    }

    public static void AddEventingPersistence(this IServiceCollection services, IConfiguration configuration) =>
        services.AddDbContext<EventingDb>(options => options.UseJoelitaireSql(configuration, "__EventingMigrationsHistory", retryOnFailure: false));

    public static void AddEvent<T>(this IServiceCollection services, string name) where T : IIntegrationEvent
    {
        services.AddSingleton(new EventType(name, typeof(T)));
        services.AddScoped<IEventInvoker, EventInvoker<T>>();
    }

    public static void MapOutbox(this ModelBuilder model, bool ownsTable = false)
    {
        var outbox = model.Entity<OutboxMessage>();
        outbox.ToTable("EventOutbox", settings => { if (!ownsTable) settings.ExcludeFromMigrations(); });
        outbox.HasKey(message => message.Id);
        outbox.Property(message => message.Type).HasMaxLength(120);
        outbox.HasIndex(message => new { message.ProcessedAt, message.NextAttemptAt });
    }
}
