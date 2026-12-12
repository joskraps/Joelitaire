namespace Joelitaire.Modules.Race;

internal sealed class PlayerRaceMatch(RaceRun host, RaceRun guest, string? winner, string? decidedBy)
{
    public RaceRun Host { get; } = host;
    public RaceRun Guest { get; } = guest;
    public string? Winner { get; private set; } = winner;
    public string? DecidedBy { get; private set; } = decidedBy;

    public RaceRun Run(bool isHost) => isHost ? Host : Guest;

    public void Resolve(DateTimeOffset now)
    {
        if (Winner is not null)
            return;

        if (Host.Status == "completed" || Guest.Status == "completed")
        {
            Winner = Host.Status == "completed" ? "host" : "guest";
            DecidedBy = "completion";
            Host.End("opponentCompleted", now);
            Guest.End("opponentCompleted", now);
        }
        else if (Host.EndedAt is not null && Guest.EndedAt is not null)
        {
            Winner = Host.Score == Guest.Score ? "draw" : Host.Score > Guest.Score ? "host" : "guest";
            DecidedBy = "points";
        }
    }

    public PlayerRaceSnapshot Snapshot() => new(Host.Snapshot(), Guest.Snapshot(), Winner, DecidedBy);
}
