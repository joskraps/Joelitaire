using System.Linq.Expressions;
using Joelitaire.Foundations.Core;
using Joelitaire.Foundations.Eventing.Abstractions;
using Joelitaire.Foundations.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Joelitaire.Foundations.Tests;

public sealed class PersistenceTests
{
    [Fact]
    public async Task Saves_stamp_audit_fields_and_clear_staged_outbox_events()
    {
        var request = new Request { PlayerId = "creator" };
        var time = new Clock { Now = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero) };
        var outbox = new RecordingWriter();
        var options = new DbContextOptionsBuilder<SampleDb>().UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .AddInterceptors(new AuditInterceptor(request, time), new DomainEventsInterceptor(outbox)).Options;
        await using var db = new SampleDb(options);
        var createdAt = time.Now;
        var entry = new Note { Text = "first" };
        var created = entry.Change("first");
        db.Add(entry);
        db.SaveChanges();
        Assert.Equal(createdAt, entry.CreatedAt);
        Assert.Equal("creator", entry.CreatedBy);
        Assert.Equal("creator", entry.UpdatedBy);
        Assert.Empty(entry.DomainEvents);
        Assert.Equal(created, Assert.Single(outbox.Messages));

        time.Now = time.Now.AddHours(1);
        request.PlayerId = "editor";
        var updated = entry.Change("second");
        await db.SaveChangesAsync();
        Assert.Equal(createdAt, entry.CreatedAt);
        Assert.Equal("creator", entry.CreatedBy);
        Assert.Equal(time.Now, entry.UpdatedAt);
        Assert.Equal("editor", entry.UpdatedBy);
        Assert.Equal(new IIntegrationEvent[] { created, updated }, outbox.Messages);
        Assert.Empty(entry.DomainEvents);

        db.Add(new Note { Text = "other" });
        await db.SaveChangesAsync();
        var page = await db.Set<Note>().OrderBy(note => note.Id).ReadPageAsync(0, 1, CancellationToken.None);
        Assert.True(page.HasMore);
        Assert.Single(db.Set<Note>().Matching(new NoteText("second")));
    }

    private sealed class SampleDb(DbContextOptions<SampleDb> options) : FoundationDbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder builder) =>
            builder.Entity<Note>().Ignore(note => note.DomainEvents);
    }

    private sealed class Note : AggregateRoot, IAuditableEntity
    {
        public int Id { get; set; }
        public required string Text { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public string? CreatedBy { get; set; }
        public DateTimeOffset? UpdatedAt { get; set; }
        public string? UpdatedBy { get; set; }

        internal NoteChanged Change(string text)
        {
            Text = text;
            var change = new NoteChanged(Guid.NewGuid());
            Raise(change);
            return change;
        }
    }

    private sealed record NoteChanged(Guid Id) : IIntegrationEvent;
    private sealed record NoteText(string Text) : ISpecification<Note>
    {
        public Expression<Func<Note, bool>> Criteria => note => note.Text == Text;
    }

    private sealed class Request : IRequestContext
    {
        public string? PlayerId { get; set; }
        public string? TraceId => "trace";
    }

    private sealed class Clock : TimeProvider
    {
        internal DateTimeOffset Now { get; set; }
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class RecordingWriter : IOutboxWriter
    {
        internal List<IIntegrationEvent> Messages { get; } = [];
        public void Stage(object transactionContext, IIntegrationEvent message) => Messages.Add(message);
    }
}
