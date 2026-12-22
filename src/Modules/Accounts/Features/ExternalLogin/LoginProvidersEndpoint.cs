using Microsoft.AspNetCore.Routing;

namespace Joelitaire.Modules.Accounts;

internal static class LoginProvidersEndpoint
{
    internal static void MapLoginProviders(this RouteGroupBuilder account) =>
        account.MapGet("/providers", (HttpRequest request, GoogleLoginSettings google, AmazonLoginSettings amazon, AppleLoginSettings apple) =>
            Results.Ok(new
            {
                Google = google.IsAvailable(request),
                GoogleSignInUrl = SignInUrl(google.Origin, "google"),
                Amazon = amazon.IsAvailable(request),
                AmazonSignInUrl = SignInUrl(amazon.Origin, "amazon"),
                Apple = apple.IsAvailable(request),
                AppleSignInUrl = SignInUrl(apple.Origin, "apple"),
            }));

    private static string? SignInUrl(Uri? origin, string provider) =>
        origin is null ? null : new Uri(origin, $"/api/account/{provider}/start").AbsoluteUri;
}
