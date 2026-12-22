using System.Text.Json;
using Joelitaire.Foundations.Core;

namespace Joelitaire.Modules.Solo;

internal sealed class SoloRecord : IHasDomainEvents
{
    private readonly List<IDomainEvent> events = [];
    IReadOnlyList<IDomainEvent> IHasDomainEvents.DomainEvents => events;
    void IHasDomainEvents.ClearDomainEvents() => events.Clear();

    public Guid Id { get; init; }
    public required string OwnerId { get; init; }
    public required string Outcome { get; set; }
    public DateTimeOffset? RankedPeriodStart { get; init; }
    public DateTimeOffset? ChallengeDay { get; init; }
    public ChallengeKind? ChallengeKind { get; init; }
    public bool IsDaily { get; init; }
    public int? DailyAttempt { get; init; }
    public DateTimeOffset? DailyPracticeDay { get; init; }
    public int Version { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public int DrawCount { get; init; } = 1;
    public int? TimerMinutes { get; init; }
    public DateTimeOffset? Deadline { get; set; }
    public bool StartedBeforeScoringCutover { get; private set; }
    public long? Score { get; set; }
    public bool TimedOut { get; set; }
    public required string State { get; set; }

    internal SoloGame Restore()
    {
        var state = JsonSerializer.Deserialize<SoloState>(State)
            ?? throw new InvalidOperationException("The stored solo game is missing its board.");
        return new SoloGame(Id, Version, Outcome, state, DrawCount, Deadline, Score, TimedOut, StartedBeforeScoringCutover,
            TimerMinutes, ChallengeKind is { } kind ? SoloChallenge.ForKind(kind) : null,
            IsDaily && RankedPeriodStart is not null ? DailyAttempt ?? 1 : null, DailyPracticeDay is not null);
    }

    internal SoloGame? RestoreRankedOrVoid(DateTimeOffset now)
    {
        try { return Restore(); }
        catch (Exception failure) when ((RankedPeriodStart is not null || DailyPracticeDay is not null) && failure is JsonException or InvalidOperationException)
        {
            Outcome = "void";
            CompletedAt = now;
            Score = null;
            Version++;
            return null;
        }
    }

    internal void Save(SoloGame game, SoloView view, DateTimeOffset now)
    {
        State = JsonSerializer.Serialize(game.Snapshot());
        Outcome = view.Outcome;
        Score = view.Score;
        TimedOut = view.TimedOut;
        Deadline = view.Deadline;
        if (view.Outcome != "inProgress")
        {
            CompletedAt = view.TimedOut ? Deadline : now;
            events.Add(new SoloCompleted(Guid.NewGuid(), OwnerId, Id, Outcome));
        }
        Version = view.Version;
    }
}
