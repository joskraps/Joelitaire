namespace Joelitaire.Modules.Race;

public sealed record CoopTotals(int Wins, int Losses, int Abandoned)
{
    public int Finished => Wins + Losses + Abandoned;
    public double? WinRate => Wins + Losses == 0 ? null : (double)Wins / (Wins + Losses);
}
