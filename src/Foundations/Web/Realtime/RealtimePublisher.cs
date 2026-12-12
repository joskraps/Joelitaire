using System.Diagnostics;
using Microsoft.AspNetCore.SignalR;

namespace Joelitaire.Foundations.Web;

public sealed class RealtimePublisher
{
    private readonly RealtimeStreams streams;
    private readonly IHubContext<PlayerHub> hub;

    internal RealtimePublisher(RealtimeStreams streams, IHubContext<PlayerHub> hub)
    {
        this.streams = streams;
        this.hub = hub;
    }

    public async Task PublishAsync(string player, RealtimeMessage message, CancellationToken cancellation)
    {
        var started = Stopwatch.GetTimestamp();
        var outcome = "failed";
        try
        {
            await hub.Clients.User(player).SendAsync("gameEvent", message, cancellation);
            outcome = streams.Publish(player, message);
        }
        finally
        {
            SseTelemetry.Published(outcome, started);
        }
    }
}
