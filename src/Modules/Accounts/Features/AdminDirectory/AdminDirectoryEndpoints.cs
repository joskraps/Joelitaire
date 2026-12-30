using Mediator;

namespace Joelitaire.Modules.Accounts;

internal static class AdminDirectoryEndpoints
{
    internal static void MapAdminDirectory(this WebApplication app)
    {
        var group = app.MapGroup("/api/admin").RequireAuthorization(AdminPermission.Console);
        group.AddEndpointFilter(async (context, next) =>
        {
            context.HttpContext.Response.Headers.CacheControl = "private, no-store";
            return await next(context);
        });

        var users = group.MapGroup("/users").RequireAuthorization(AdminPermission.ReadUsers);
        group.MapGet("/access", () => Results.Ok(new { permissions = new[] { AdminPermission.Console, AdminPermission.ReadUsers } }))
            .RequireAuthorization(AdminPermission.ReadUsers);
        users.MapGet("/", async (string? search, int? page, IMediator mediator, CancellationToken cancellation) =>
            Results.Ok(await mediator.Send(new ReadAdminUsers(search, page ?? 1), cancellation)));
        users.MapGet("/{id}", async (string id, IMediator mediator, CancellationToken cancellation) =>
            id.Length <= 450 && await mediator.Send(new ReadAdminUser(id), cancellation) is { } user
                ? Results.Ok(user)
                : Results.NotFound());
    }
}
