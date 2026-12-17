using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Joelitaire.Modules.Race;
using Joelitaire.Modules.Solo;

namespace Joelitaire.Modules.Profile;

internal static class ReadPlacementAwardsEndpoint
{
    internal static async Task<PlacementAwardView[]> HandleAsync(ClaimsPrincipal player, HttpResponse response,
        SoloPlacementAwards solo, RacePlacementAwards race, CancellationToken ct)
    {
        response.Headers.CacheControl = "private, no-store";
        var owner = PlayerSession.UserId(player);
        var soloAwards = await solo.ReadAsync(owner, ct);
        var raceAwards = await race.ReadAsync(owner, ct);
        return soloAwards.Select(item => new PlacementAwardView(item.Mode, item.PeriodStart, item.Rank))
            .Concat(raceAwards.Select(item => new PlacementAwardView("ranked-race", item.PeriodStart, item.Rank)))
            .OrderByDescending(item => item.PeriodStart).ThenBy(item => item.Mode, StringComparer.Ordinal).ToArray();
    }
}
