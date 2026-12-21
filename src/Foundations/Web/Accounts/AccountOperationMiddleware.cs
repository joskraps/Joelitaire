using Joelitaire.Foundations.Core;

namespace Joelitaire.Foundations.Web;

internal sealed class AccountOperationMiddleware(RequestDelegate next, AccountDeletionBarrier barrier)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/api") ||
            context.Request.Path.StartsWithSegments("/api/realtime"))
        {
            await next(context);
            return;
        }

        var exclusive = HttpMethods.IsPost(context.Request.Method) &&
            context.Request.Path.StartsWithSegments("/api/account/delete");
        using var operation = await barrier.EnterAsync(exclusive, context.RequestAborted);
        await next(context);
    }
}
