using Joelitaire.Foundations.Web;

namespace Joelitaire.Modules.Accounts;

public static class AccountEndpoints
{
    public static void MapAccounts(this WebApplication app)
    {
        var routes = app.MapGroup("/api/account").WithTags("Account");
        routes.MapGet("/support", ReadSupportEndpoint.Handle).AllowAnonymous();
        routes.MapGoogleLogin();
        routes.MapSubjectLogin<AmazonLoginSettings>("amazon");
        routes.MapSubjectLogin<AppleLoginSettings>("apple");
        routes.MapLoginProviders();
        routes.MapAccountEmail();
        routes.MapPasswordRecovery();
        routes.MapDeleteAccount();
        routes.MapDeckArtwork();
        routes.MapPost("/register", RegisterEndpoint.HandleAsync).RequireRateLimiting(AccountRateLimit.PolicyName);
        routes.MapPost("/login", LoginEndpoint.HandleAsync).RequireRateLimiting(AccountRateLimit.PolicyName);
        routes.MapPost("/logout", LogoutEndpoint.Handle);
        routes.MapGet("/session", ReadSessionEndpoint.HandleAsync).RequireAuthorization();
        routes.MapPost("/display-name", UpdateDisplayNameEndpoint.HandleAsync).RequireAuthorization();
        routes.MapPost("/password", ChangePasswordEndpoint.HandleAsync).RequireAuthorization()
            .RequireRateLimiting(AccountRateLimit.PolicyName);
    }
}
