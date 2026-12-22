using Joelitaire.Modules.Gameplay;

namespace Joelitaire.Modules.Solo;

internal sealed class SoloGame(Guid id, int version, string outcome, SoloState state,
    int drawCount, DateTimeOffset? deadline, long? score, bool timedOut, bool startedBeforeScoringCutover = false,
    int? timerMinutes = null, SoloChallenge? challenge = null, int? dailyAttempt = null, bool dailyPractice = false)
{
    private const int UndoLimit = 100;
    private readonly LinkedList<KlondikeBoard> history = new(state.History.Select(KlondikeBoard.Restore));
    private readonly LinkedList<long?> scoreHistory = new(state.ScoreHistory ?? new long?[state.History.Length]);
    private KlondikeBoard board = KlondikeBoard.Restore(state.Board);
    private string outcome = outcome;
    private int version = version;
    private long? score = state.RawScore ?? score;
    private bool timedOut = timedOut;
    private DateTimeOffset? deadline = deadline;

    internal static SoloGame Deal(int drawCount, DateTimeOffset? deadline, int? timerMinutes = null) =>
        Deal(KlondikeBoard.Deal(), drawCount, deadline, timerMinutes);

    internal static SoloGame Deal(KlondikeBoard board, int drawCount, DateTimeOffset? deadline, int? timerMinutes = null,
        SoloChallenge? challenge = null) =>
        new(Guid.NewGuid(), 0, "inProgress", new(board.Snapshot(), [], []), drawCount, deadline, 0, false,
            timerMinutes: timerMinutes, challenge: challenge);

    internal SoloView Read(DateTimeOffset now) => new(
        id, version, outcome, history.Count > 0, board.Stock.Count, board.Waste.Count,
        board.Waste.Count == 0 ? null : Show(board.Waste[^1]),
        board.Tableau.Select(pile => pile.Select(card => card.FaceUp ? Show(card) : null).ToArray()).ToArray(),
        board.Foundations.Select(pile => pile.Count == 0 ? null : Show(pile[^1])).ToArray(),
        drawCount, deadline, now, ReportedScore, timedOut, board.Waste.TakeLast(drawCount).Select(Show).ToArray(),
        timerMinutes, challenge?.Read(board), dailyAttempt, dailyPractice);

    internal SoloState Snapshot() => new(board.Snapshot(),
        history.Select(previous => previous.Snapshot()).ToArray(), scoreHistory.ToArray(), score);

    private long? ReportedScore => score is { } raw && !startedBeforeScoringCutover
        ? DailyPeriod.AdjustScore(GameScoring.ReportedScore(raw, outcome == "won"), outcome == "won", dailyAttempt) : score;

    internal bool Expire(DateTimeOffset now)
    {
        if (outcome != "inProgress" || deadline is null || deadline > now)
            return false;

        timedOut = true;
        Finish("lost");
        version++;
        return true;
    }

    internal CommandResult Execute(SoloCommand command, DateTimeOffset now)
    {
        if (Expire(now))
            return new(Read(now));

        if (outcome != "inProgress")
            return new(null, "The game has ended.");

        if (command.Action == "undo")
        {
            if (history.Last is not { } previous)
                return new(null, "There is no action to undo.");

            board = previous.Value;
            score = scoreHistory.Last!.Value;
            history.RemoveLast();
            scoreHistory.RemoveLast();
        }
        else if (command.Action == "concede")
        {
            Finish("lost");
        }
        else
        {
            if (command.Action == "recycle" && challenge is { AllowRecycle: false })
                return new(null, "This challenge allows only one pass through the stock.");

            var play = ScoredPlay.Apply(board, command.Action, command.From, command.To, command.Count ?? 1, drawCount);
            if (play is null)
                return new(null, "The action is not legal for this board.");

            if (timerMinutes is { } minutes)
                deadline ??= now.AddMinutes(minutes);
            history.AddLast(board);
            scoreHistory.AddLast(score);
            if (history.Count > UndoLimit)
            {
                history.RemoveFirst();
                scoreHistory.RemoveFirst();
            }

            score += play.Points;
            board = play.Board;
            if (board.IsWon)
            {
                score += GameScoring.TimedWinBonus(deadline, now);
                Finish("won");
            }
            else if (challenge is not null && challenge.Count(board) == challenge.Goal)
                Finish("won");
        }

        version++;
        return new(Read(now));
    }

    private void Finish(string result)
    {
        outcome = result;
        history.Clear();
        scoreHistory.Clear();
    }

    private static CardView Show(Card card) => new(card.Suit.ToString().ToLowerInvariant(), card.Rank);
}
