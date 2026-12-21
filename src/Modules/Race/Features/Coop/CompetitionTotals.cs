namespace Joelitaire.Modules.Race;

public sealed record CompetitionTotals(int Wins, int Losses, int Draws, int Abandoned)
{
    public int Finished => Wins + Losses + Draws + Abandoned;
    public double? WinRate => Wins + Losses == 0 ? null : (double)Wins / (Wins + Losses);
}
