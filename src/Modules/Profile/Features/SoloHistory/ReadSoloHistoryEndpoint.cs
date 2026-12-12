using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Joelitaire.Modules.Solo;
using Mediator;

namespace Joelitaire.Modules.Profile;

internal static class ReadSoloHistoryEndpoint
{
    internal static async ValueTask<SoloHistoryPage> HandleAsync(int? page, ClaimsPrincipal player,
        IMediator mediator, CancellationToken cancellation) =>
        await mediator.Send(new ReadSoloHistory(PlayerSession.UserId(player), page ?? 1), cancellation).ConfigureAwait(false);
}
