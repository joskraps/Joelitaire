namespace Joelitaire.Foundations.Web;

internal sealed class RealtimeOriginMiddleware(RequestDelegate next, IConfiguration configuration)
{
    private readonly string[] allowedOrigins = configuration.GetSection("Web:AllowedOrigins").Get<string[]>() ?? [];

    public Task InvokeAsync(HttpContext context)
    {
        var origin = context.Request.Headers.Origin.ToString();
        if (context.Request.Path.StartsWithSegments("/api/realtime/hub") &&
            !string.IsNullOrEmpty(origin) &&
            !string.Equals(origin, $"{context.Request.Scheme}://{context.Request.Host}", StringComparison.OrdinalIgnoreCase) &&
            !allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        return next(context);
    }
}
