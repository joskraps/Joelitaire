using OpenTelemetry.Metrics;
using Joelitaire.Foundations.Core;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Joelitaire.Foundations.Web;

public static class WebDefaults
{
    public static void AddJoelitaireWeb(this WebApplicationBuilder builder,
        Action<MeterProviderBuilder, bool>? configureApplicationMetrics = null)
    {
        builder.Services.TryAddSingleton<OperationBarrier>();
        builder.AddWebObservability(configureApplicationMetrics);
        builder.Services.AddTransient(typeof(global::Mediator.IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<Joelitaire.Foundations.Core.IRequestContext, HttpRequestContext>();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.AddRealtime();
        builder.AddWebLocalization();
        builder.AddTrustedProxies();
        builder.AddWebCors();
        builder.AddWebRateLimits();
        builder.AddOutboundHttp();
        builder.AddWebHealth();
        builder.Services.AddOpenApi();
        builder.Services.AddProblemDetails();
    }

    public static void UseJoelitaireWeb(this WebApplication app, Action<WebApplication>? configureBeforeAuthentication = null)
    {
        app.UseWebObservability();
        app.UseWebExceptions();
        app.UseForwardedHeaders();
        app.UseMiddleware<RealtimeOriginMiddleware>();
        app.UseMiddleware<SecurityHeadersMiddleware>();
        app.UseMiddleware<ApiVersionHeaderMiddleware>();
        app.UseRequestLocalization();
        app.UseRouting();
        app.UseCors();
        app.MapWebHealth();
        app.MapWebDocumentation();
        app.UseMiddleware<ApiRequestHeaderMiddleware>();
        configureBeforeAuthentication?.Invoke(app);
        app.UseAuthentication();
        app.UseRateLimiter();
        app.UseAuthorization();
        app.MapRealtime();
    }
}
