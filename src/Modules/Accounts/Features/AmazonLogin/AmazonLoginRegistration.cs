using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OAuth;

namespace Joelitaire.Modules.Accounts;

internal static class AmazonLoginRegistration
{
    internal static void AddAmazonLogin(this WebApplicationBuilder builder)
    {
        var config = builder.Configuration.GetSection("Authentication:Amazon");
        var authorizationEndpoint = ProviderEndpoint.Read(config, "AuthorizationEndpoint", "https://www.amazon.com/ap/oa");
        var tokenEndpoint = ProviderEndpoint.Read(config, "TokenEndpoint", "https://api.amazon.com/auth/o2/token");
        var userInformationEndpoint = ProviderEndpoint.Read(config, "UserInformationEndpoint", "https://api.amazon.com/user/profile");
        var tokenInfoEndpoint = ProviderEndpoint.Read(config, "TokenInfoEndpoint", "https://api.amazon.com/auth/o2/tokeninfo");
        var clientId = config["ClientId"];
        var secret = config["ClientSecret"];
        var configured = config.GetValue("Enabled", false) &&
            !string.IsNullOrWhiteSpace(clientId) && !string.IsNullOrWhiteSpace(secret);
        Uri? origin = null;
        if (configured && (!Uri.TryCreate(config["Origin"], UriKind.Absolute, out origin) ||
            origin.Scheme != Uri.UriSchemeHttps || origin.PathAndQuery != "/" ||
            origin.Fragment.Length != 0 || origin.UserInfo.Length != 0))
            throw new InvalidOperationException("Configure Authentication:Amazon:Origin as an HTTPS app origin.");

        builder.Services.AddSingleton(new AmazonLoginSettings(origin, tokenInfoEndpoint));
        if (!configured) return;

        builder.Services.AddAuthentication()
            .AddCookie(AmazonLoginSettings.TemporaryScheme, options =>
            {
                options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
                options.SlidingExpiration = false;
                options.Cookie.Name = "joelitaire.amazon";
                options.Cookie.Path = "/api/account/amazon";
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            })
            .AddOAuth<OAuthOptions, AmazonOAuthHandler>(AmazonLoginSettings.Provider, options =>
            {
                options.ClientId = clientId!;
                options.ClientSecret = secret!;
                options.AuthorizationEndpoint = authorizationEndpoint;
                options.TokenEndpoint = tokenEndpoint;
                options.UserInformationEndpoint = userInformationEndpoint;
                options.Scope.Add("profile:user_id");
                options.UsePkce = true;
                options.SignInScheme = AmazonLoginSettings.TemporaryScheme;
                options.CallbackPath = AmazonLoginSettings.CallbackPath;
                options.RemoteAuthenticationTimeout = TimeSpan.FromMinutes(5);
                options.SaveTokens = false;
                options.BackchannelHttpHandler = new HttpClientHandler { AllowAutoRedirect = false };
                options.Events.OnRemoteFailure = async context =>
                {
                    await context.HttpContext.SignOutAsync(AmazonLoginSettings.TemporaryScheme);
                    context.HandleResponse();
                    context.Response.Redirect(AmazonLoginSettings.FailedPage);
                };
            });
    }
}
