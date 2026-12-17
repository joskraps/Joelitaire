namespace Joelitaire.Modules.Solo;

internal static class SoloGameQueries
{
    internal static IQueryable<SoloRecord> InMode(this IQueryable<SoloRecord> games, bool weekly, bool daily, bool challenge) =>
        challenge ? games.Where(game => game.ChallengeDay != null) :
        weekly || daily ? games.Where(game => game.RankedPeriodStart != null && game.IsDaily == daily) :
        games.Where(game => game.RankedPeriodStart == null && game.ChallengeDay == null);
}
