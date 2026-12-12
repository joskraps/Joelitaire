namespace Joelitaire.Foundations.Web;

internal sealed class ApiVersionHeaderMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.Headers["api-supported-versions"] = "1.0";
            var version = context.Request.Headers["X-Api-Version"];
            if (version.Count > 0 && version != "1" && version != "1.0")
            {
                await Results.Problem(statusCode: 400, title: "Unsupported API version.").ExecuteAsync(context);
                return;
            }
        }

        await next(context);
    }
}
