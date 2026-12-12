namespace Joelitaire.Foundations.Web;

public sealed class GameModeOptions
{
    public bool Solo { get; init; } = true;
    public bool PrivateCoop { get; init; }
    public bool SharedBoardCompetition { get; init; }
    public bool RankedRace { get; init; }
    public bool DailySolo { get; init; }
    public bool WeeklySolo { get; init; }
    public bool SameDealRace { get; init; }
}
