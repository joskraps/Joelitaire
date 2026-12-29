namespace Joelitaire.Modules.Race;

public sealed record RankedStandingView(long Rank, int Points, int Wins, int Draws, int Losses,
    string DisplayName, bool IsYou, bool InPage);
