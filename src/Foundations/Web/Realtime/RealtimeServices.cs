using Microsoft.AspNetCore.SignalR;

namespace Joelitaire.Foundations.Web;

internal static class RealtimeServices
{
    internal static void AddRealtime(this WebApplicationBuilder builder)
    {
        builder.Services.AddSignalR();
        builder.Services.AddSingleton<RealtimeStreams>();
        builder.Services.AddSingleton(services => new RealtimePublisher(
            services.GetRequiredService<RealtimeStreams>(), services.GetRequiredService<IHubContext<PlayerHub>>()));
        builder.Services.AddSingleton<IUserIdProvider, PlayerHubIdentity>();
    }
}
