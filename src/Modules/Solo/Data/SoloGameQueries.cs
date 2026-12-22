namespace Joelitaire.Modules.Solo;

internal static class SoloGameQueries
{
    internal static IQueryable<SoloRecord> InMode(this IQueryable<SoloRecord> games, bool weekly, bool daily, bool challenge) =>
        challenge ? games.Where(game => game.ChallengeDay != null) :
        daily ? games.Where(game => game.IsDaily) :
        weekly ? games.Where(game => game.RankedPeriodStart != null && !game.IsDaily) :
        games.Where(game => game.RankedPeriodStart == null && game.ChallengeDay == null && !game.IsDaily);
}
