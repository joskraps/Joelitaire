using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Joelitaire.Modules.Race;
using Joelitaire.Modules.Solo;

namespace Joelitaire.Modules.Profile;

internal static class ReadProfileEndpoint
{
    internal static async Task<ProfileView> HandleAsync(ClaimsPrincipal player, SoloResultsReader solo,
        RaceResultsReader race, TimeProvider clock, CancellationToken cancellation)
    {
        var owner = PlayerSession.UserId(player);
        var soloTotals = await solo.ReadTotalsAsync(owner, cancellation);
        var botTotals = await race.ReadBotTotalsAsync(owner, cancellation);
        var playerTotals = await race.ReadPlayerTotalsAsync(owner, cancellation);

        return new(
            new(soloTotals.Wins, soloTotals.Losses, 0),
            new(botTotals.Wins, botTotals.Losses, botTotals.Draws),
            new(playerTotals.Wins, playerTotals.Losses, playerTotals.Draws),
            await solo.ReadRankedSummaryAsync(owner, clock.GetUtcNow(), cancellation),
            await race.ReadCoopTotalsAsync(owner, cancellation),
            await race.ReadCompetitionTotalsAsync(owner, cancellation));
    }
}
