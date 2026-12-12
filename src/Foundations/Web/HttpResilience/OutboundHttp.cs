using Microsoft.Extensions.Http.Resilience;

namespace Joelitaire.Foundations.Web;

internal static class OutboundHttp
{
    internal static void AddOutboundHttp(this WebApplicationBuilder builder) =>
        builder.Services.ConfigureHttpClientDefaults(client => client.AddStandardResilienceHandler(options =>
            options.Retry.DisableForUnsafeHttpMethods()));
}
