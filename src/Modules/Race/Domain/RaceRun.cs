using Joelitaire.Modules.Gameplay;

namespace Joelitaire.Modules.Race;

public sealed class RaceRun(KlondikeBoard board, int drawCount, bool startedBeforeScoringCutover = false)
{
    private readonly LinkedList<ScoredPlay> undo = [];

    public KlondikeBoard Board { get; private set; } = board;
    private long? rawScore = 0;

    public long? Score => rawScore is { } raw && !startedBeforeScoringCutover
        ? GameScoring.ReportedScore(raw, Status == "completed") : rawScore;
    public int Version { get; private set; }
    public DateTimeOffset? EndedAt { get; private set; }
    public string Status { get; private set; } = "playing";
    public bool CanUndo => undo.Count > 0;

    internal RaceRunSnapshot Snapshot() => new(Board.Snapshot(), rawScore, Version, EndedAt, Status,
        undo.Select(previous => new RaceUndoSnapshot(previous.Board.Snapshot(), previous.Points)).ToArray());

    internal static RaceRun Restore(RaceRunSnapshot state, int drawCount, bool startedBeforeScoringCutover = false)
    {
        var run = new RaceRun(KlondikeBoard.Restore(state.Board), drawCount, startedBeforeScoringCutover)
        {
            rawScore = state.Score,
            Version = state.Version,
            EndedAt = state.EndedAt,
            Status = state.Status
        };
        foreach (var previous in state.Undo)
            run.undo.AddLast(new ScoredPlay(KlondikeBoard.Restore(previous.Board), previous.Score));
        return run;
    }

    public bool Apply(BotAction action, DateTimeOffset now)
    {
        if (EndedAt is not null)
            return false;

        if (action.Action == "concede")
        {
            End("conceded", now);
            return true;
        }

        if (action.Action == "undo")
        {
            if (undo.Last is not { } previous)
                return false;

            Board = previous.Value.Board;
            rawScore = previous.Value.Points;
            undo.RemoveLast();
        }
        else
        {
            var play = ScoredPlay.Apply(Board, action.Action, action.From, action.To, action.Count, drawCount);
            if (play is null)
                return false;

            undo.AddLast(new ScoredPlay(Board, rawScore.GetValueOrDefault()));
            if (undo.Count > 100)
                undo.RemoveFirst();

            Board = play.Board;
            rawScore += play.Points;
            if (Board.IsWon)
            {
                End("completed", now);
                return true;
            }
        }

        Version++;
        return true;
    }

    internal void End(string status, DateTimeOffset now)
    {
        if (EndedAt is not null)
            return;
        EndedAt = now;
        Status = status;
        undo.Clear();
        Version++;
    }
}
