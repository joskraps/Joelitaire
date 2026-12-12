using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Joelitaire.Modules.Solo;

namespace Joelitaire.Modules.Profile;

internal static class ReadTopScoresEndpoint
{
    internal static async Task<TopScoresMode[]> HandleAsync(ClaimsPrincipal player, SoloResultsReader solo,
        CancellationToken cancellation)
    {
        var configurations = await solo.ReadTopScoresAsync(PlayerSession.UserId(player), cancellation);
        return configurations.Length == 0 ? [] : [new("singlePlayer", configurations)];
    }
}
