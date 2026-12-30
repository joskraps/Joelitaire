using Joelitaire.Foundations.Security;
using Microsoft.AspNetCore.Authorization;

namespace Joelitaire.Modules.Accounts;

internal sealed record AdminPermission(string Name) : IAuthorizationRequirement
{
    internal const string Console = "admin.console";
    internal const string ReadUsers = "admin.users.read";
}

internal static class AdminAuthorization
{
    internal static void AddAdminAuthorization(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .AddPolicy(AdminPermission.Console, policy => policy.RequireAuthenticatedUser().AddRequirements(new AdminPermission(AdminPermission.Console)))
            .AddPolicy(AdminPermission.ReadUsers, policy => policy.RequireAuthenticatedUser().AddRequirements(new AdminPermission(AdminPermission.ReadUsers)));
        services.AddScoped<IAuthorizationHandler, AdminPermissionHandler>();
    }
}

internal sealed class AdminPermissionHandler(AccountDb db) : AuthorizationHandler<AdminPermission>
{
    private Task<bool>? administrator;

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, AdminPermission requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true ||
            requirement.Name is not (AdminPermission.Console or AdminPermission.ReadUsers) ||
            context.Resource is not HttpContext http)
            return;

        administrator ??= AdminMembership.IsAdministratorAsync(db, PlayerSession.UserId(context.User), http.RequestAborted);
        if (await administrator)
            context.Succeed(requirement);
    }
}
