namespace Joelitaire.Modules.Profile;

internal sealed record ModeResults(int Wins, int Losses, int Draws)
{
    public int Finished => Wins + Losses + Draws;
    public double? WinRate => Wins + Losses == 0 ? null : (double)Wins / (Wins + Losses);
}
