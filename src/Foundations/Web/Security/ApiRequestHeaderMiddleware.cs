namespace Joelitaire.Foundations.Web;

internal sealed class ApiRequestHeaderMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/api") && HttpMethods.IsPost(context.Request.Method) &&
            context.Request.Headers["X-Joelitaire-Request"] != "1")
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        return next(context);
    }
}
