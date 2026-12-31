using Microsoft.AspNetCore.Routing;

namespace Joelitaire.Foundations.Web;

public static class AvailabilityEndpoints
{
    public static RouteGroupBuilder RequireAvailability<TPolicy>(this RouteGroupBuilder routes, Func<TPolicy, bool> isAvailable)
        where TPolicy : notnull =>
        routes.AddEndpointFilter((context, next) =>
            isAvailable(context.HttpContext.RequestServices.GetRequiredService<TPolicy>())
                ? next(context)
                : ValueTask.FromResult<object?>(Results.NotFound()));
}
