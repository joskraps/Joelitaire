using System.Text.Json;

namespace Joelitaire.Modules.Race;

internal sealed class BotMatchRecord
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string OwnerId { get; init; }
    public int DrawCount { get; init; }
    public int? CountdownMinutes { get; init; }
    public bool GuaranteedSolvable { get; init; }
    public BotDifficulty Difficulty { get; init; }
    public DateTimeOffset StartsAt { get; init; }
    public DateTimeOffset? DueAt { get; private set; }
    public bool Active { get; set; } = true;
    public DateTimeOffset? CompletedAt { get; private set; }
    public string? Winner { get; private set; }
    public string? DecidedBy { get; private set; }
    public string? PlayerStatus { get; private set; }
    public string? BotStatus { get; private set; }
    public bool StartedBeforeScoringCutover { get; private set; }
    public long? PlayerScore { get; private set; }
    public long? BotScore { get; private set; }
    public long? PlayerMilliseconds { get; private set; }
    public long? BotMilliseconds { get; private set; }
    public int Revision { get; private set; }
    public string State { get; private set; } = "";
    public byte[] Version { get; set; } = [];

    internal BotExhibitionMatch Restore() =>
        BotExhibitionMatch.Restore(JsonSerializer.Deserialize<BotMatchSnapshot>(State)!, DrawCount,
            CountdownMinutes, Difficulty, StartsAt, StartedBeforeScoringCutover);

    internal void Save(BotExhibitionMatch match, BotMatchView view)
    {
        Revision = view.Revision;
        State = JsonSerializer.Serialize(match.Snapshot());
        DueAt = view.Game is null ? StartsAt : new[] { match.NextBotActionAt, match.Deadline }.Min(value => value ?? DateTimeOffset.MaxValue);
        if (DueAt == DateTimeOffset.MaxValue)
            DueAt = null;

        if (match.Winner is null)
            return;

        Active = false;
        DueAt = null;
        CompletedAt = match.Player.EndedAt > match.Bot.EndedAt ? match.Player.EndedAt : match.Bot.EndedAt;
        Winner = match.Winner;
        DecidedBy = match.DecidedBy;
        PlayerStatus = match.Player.Status;
        BotStatus = match.Bot.Status;
        PlayerScore = match.Player.Score;
        BotScore = match.Bot.Score;
        PlayerMilliseconds = Elapsed(match.Player.EndedAt, match.ClockStartedAt);
        BotMilliseconds = Elapsed(match.Bot.EndedAt, match.ClockStartedAt);
    }

    private static long? Elapsed(DateTimeOffset? end, DateTimeOffset? start) =>
        end is { } at ? start is { } began ? (long)(at - began).TotalMilliseconds : 0 : null;
}
