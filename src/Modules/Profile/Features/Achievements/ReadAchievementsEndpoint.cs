using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Joelitaire.Modules.Race;
using Joelitaire.Modules.Solo;

namespace Joelitaire.Modules.Profile;

internal static class ReadAchievementsEndpoint
{
    internal static async Task<SoloBadgeView[]> HandleAsync(ClaimsPrincipal player, HttpResponse response,
        SoloAchievements solo, RaceAchievements race, CancellationToken cancellation)
    {
        response.Headers.CacheControl = "private, no-store";
        var owner = PlayerSession.UserId(player);
        var soloBadges = await solo.ReadAsync(owner, cancellation);
        var raceBadges = await race.ReadAsync(owner, cancellation);
        return [.. soloBadges, .. raceBadges.Select(badge => new SoloBadgeView(
            badge.Id, badge.Name, badge.Rule, badge.Goal, badge.Progress ?? (badge.EarnedGameId.HasValue ? 1 : 0), badge.EarnedGameId, badge.EarnedAt))];
    }
}
