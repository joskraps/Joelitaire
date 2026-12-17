using Joelitaire.Foundations.Eventing.Abstractions;

namespace Joelitaire.Modules.Solo;

internal sealed class AwardSoloBadges(SoloAchievements achievements) : IIntegrationEventHandler<SoloCompleted>
{
    public async Task HandleAsync(SoloCompleted message, CancellationToken cancellation)
    {
        if (message.Outcome == "won")
            await achievements.ReadAsync(message.PlayerId, cancellation);
    }
}
