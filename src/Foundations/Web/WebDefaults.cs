using Joelitaire.Foundations.Core;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Joelitaire.Foundations.Web;

public static class WebDefaults
{
    public static void AddJoelitaireWeb(this WebApplicationBuilder builder)
    {
        builder.Services.TryAddSingleton<AccountDeletionBarrier>();
        builder.AddWebObservability();
        builder.Services.AddTransient(typeof(global::Mediator.IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<Joelitaire.Foundations.Core.IRequestContext, HttpRequestContext>();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.AddRealtime();
        builder.Services.AddOptions<GameModeOptions>().Bind(builder.Configuration.GetSection("GameModes"));
        builder.Services.AddSingleton<GameModeAvailability>();
        builder.AddWebLocalization();
        builder.AddTrustedProxies();
        builder.AddWebCors();
        builder.AddAccountRateLimit();
        builder.AddOutboundHttp();
        builder.AddWebHealth();
        builder.Services.AddOpenApi();
        builder.Services.AddProblemDetails();
    }

    public static void UseJoelitaireWeb(this WebApplication app)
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
        app.UseMiddleware<AccountOperationMiddleware>();
        app.UseAuthentication();
        app.UseRateLimiter();
        app.UseAuthorization();
        app.MapGameModes();
        app.MapRealtime();
    }
}
