using Joelitaire.Foundations.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Foundations.Eventing;

internal sealed class EventingDb(DbContextOptions<EventingDb> options) : FoundationDbContext(options)
{
    internal DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();
    internal DbSet<InboxMessage> Inbox => Set<InboxMessage>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.MapOutbox(ownsTable: true);
        builder.Entity<InboxMessage>().ToTable("EventInbox").HasKey(message => message.Id);
    }
}
