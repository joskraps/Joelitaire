using Joelitaire.Modules.Gameplay;

namespace Joelitaire.Modules.Race;

public sealed class BotExhibitionMatch
{
    private readonly TimeSpan botInterval;
    private bool botPlayedSinceRecycle;

    public DateTimeOffset StartsAt { get; }
    private readonly bool clockStartsOnPlay;
    internal DateTimeOffset? ClockStartedAt { get; private set; }
    internal int? CountdownMinutes { get; }
    public DateTimeOffset? Deadline => CountdownMinutes is { } minutes ? ClockStartedAt?.AddMinutes(minutes) : null;
    public BotDifficulty Difficulty { get; }
    public DateTimeOffset? NextBotActionAt { get; private set; }
    public RaceRun Player { get; private set; }
    public RaceRun Bot { get; private set; }
    public string? Winner { get; private set; }
    public string? DecidedBy { get; private set; }

    public BotExhibitionMatch(KlondikeBoard deal, int drawCount, int? countdownMinutes, BotDifficulty difficulty,
        DateTimeOffset startsAt, bool clockStartsOnPlay = false)
    {
        if (drawCount is not (1 or 3))
            throw new ArgumentOutOfRangeException(nameof(drawCount));
        if (countdownMinutes is < 1 or > 30)
            throw new ArgumentOutOfRangeException(nameof(countdownMinutes));

        botInterval = difficulty switch
        {
            BotDifficulty.Relaxed => TimeSpan.FromSeconds(4),
            BotDifficulty.Standard => TimeSpan.FromSeconds(3),
            BotDifficulty.Quick => TimeSpan.FromSeconds(2),
            _ => throw new ArgumentOutOfRangeException(nameof(difficulty))
        };
        Difficulty = difficulty;
        StartsAt = startsAt;
        this.clockStartsOnPlay = clockStartsOnPlay;
        CountdownMinutes = countdownMinutes;
        ClockStartedAt = clockStartsOnPlay ? null : startsAt;
        NextBotActionAt = ClockStartedAt + botInterval;
        Player = new(deal.Copy(), drawCount);
        Bot = new(deal.Copy(), drawCount);
    }

    internal BotMatchSnapshot Snapshot() =>
        new(Player.Snapshot(), Bot.Snapshot(), botPlayedSinceRecycle, NextBotActionAt, Winner, DecidedBy,
            clockStartsOnPlay, ClockStartedAt);

    internal static BotExhibitionMatch Restore(BotMatchSnapshot state, int drawCount, int? countdownMinutes,
        BotDifficulty difficulty, DateTimeOffset startsAt, bool startedBeforeScoringCutover = false) =>
        new(new KlondikeBoard(), drawCount, countdownMinutes, difficulty, startsAt, state.ClockStartsOnPlay)
        {
            ClockStartedAt = state.ClockStartsOnPlay ? state.ClockStartedAt : startsAt,
            Player = RaceRun.Restore(state.Player, drawCount, startedBeforeScoringCutover),
            Bot = RaceRun.Restore(state.Bot, drawCount, startedBeforeScoringCutover),
            botPlayedSinceRecycle = state.BotPlayedSinceRecycle,
            NextBotActionAt = state.NextBotActionAt,
            Winner = state.Winner,
            DecidedBy = state.DecidedBy
        };

    public bool ApplyPlayerAction(BotAction action, int expectedVersion, DateTimeOffset receivedAt)
    {
        AdvanceBotThrough(receivedAt, includeBoundary: false);
        if (Winner is not null || receivedAt < StartsAt || Player.Version != expectedVersion ||
            !Player.Apply(action, receivedAt))
            return false;

        if (ClockStartedAt is null)
        {
            if (action.Action == "concede")
                Bot.End("conceded", receivedAt);
            else
            {
                ClockStartedAt = receivedAt;
                NextBotActionAt = receivedAt + botInterval;
            }
        }

        Resolve(receivedAt);
        return true;
    }

    public void Tick(DateTimeOffset now) => AdvanceBotThrough(now, includeBoundary: true);

    private void AdvanceBotThrough(DateTimeOffset now, bool includeBoundary)
    {
        while (Winner is null && NextBotActionAt is { } due && (due < now || includeBoundary && due == now) &&
            (Deadline is null || due < Deadline))
        {
            var action = BotOpponent.ChooseAction(Bot.Board, botPlayedSinceRecycle);
            if (!Bot.Apply(action, due))
                throw new InvalidOperationException("The bot selected an illegal action.");

            if (action.Action == "move")
                botPlayedSinceRecycle = true;
            if (action.Action == "recycle")
                botPlayedSinceRecycle = false;
            NextBotActionAt = Bot.EndedAt is null ? due + botInterval : null;
            Resolve(due);
        }

        if (Winner is null && Deadline is { } deadline && now >= deadline)
        {
            Player.End("timedOut", deadline);
            Bot.End("timedOut", deadline);
            Resolve(deadline);
        }
    }

    private void Resolve(DateTimeOffset now)
    {
        if (Player.Status == "completed" || Bot.Status == "completed")
        {
            Winner = Player.Status == "completed" ? "player" : "bot";
            DecidedBy = "completion";
            Player.End("opponentCompleted", now);
            Bot.End("opponentCompleted", now);
        }
        else if (Player.EndedAt is not null && Bot.EndedAt is not null)
        {
            Winner = Player.Score == Bot.Score ? "draw" : Player.Score > Bot.Score ? "player" : "bot";
            DecidedBy = "points";
        }

        if (Winner is not null)
            NextBotActionAt = null;
    }
}
