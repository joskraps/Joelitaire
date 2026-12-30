using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.DataProtection;

namespace Joelitaire.Modules.Accounts;

internal static class AppleLoginRegistration
{
    internal static void AddAppleLogin(this WebApplicationBuilder builder)
    {
        var config = builder.Configuration.GetSection("Authentication:Apple");
        var authorizationEndpoint = ProviderEndpoint.Read(config, "AuthorizationEndpoint", AppleLoginSettings.Issuer + "/auth/authorize");
        var tokenEndpoint = ProviderEndpoint.Read(config, "TokenEndpoint", AppleLoginSettings.Issuer + "/auth/token");
        var keysEndpoint = ProviderEndpoint.Read(config, "KeysEndpoint", AppleLoginSettings.Issuer + "/auth/keys");
        var revocationEndpoint = ProviderEndpoint.Read(config, "RevocationEndpoint", AppleLoginSettings.Issuer + "/auth/revoke");
        var clientId = config["ClientId"];
        var teamId = config["TeamId"];
        var keyId = config["KeyId"];
        var privateKey = config["PrivateKey"];
        var credentials = new[] { clientId, teamId, keyId, privateKey }.All(value => !string.IsNullOrWhiteSpace(value));
        var enabled = config.GetValue("Enabled", false) && credentials;
        Uri? origin = null;
        if (enabled && (!Uri.TryCreate(config["Origin"], UriKind.Absolute, out origin) ||
            origin.Scheme != Uri.UriSchemeHttps || origin.PathAndQuery != "/" || origin.Fragment.Length != 0 || origin.UserInfo.Length != 0))
            throw new InvalidOperationException("Configure Authentication:Apple:Origin as an HTTPS app origin.");

        var settings = new AppleLoginSettings(origin, clientId, teamId, keyId, privateKey, keysEndpoint, revocationEndpoint);
        builder.Services.AddSingleton(settings);
        builder.Services.AddHttpClient(AppleTokens.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(10)).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        builder.Services.AddScoped(services => new AppleTokens(settings, services.GetRequiredService<IDataProtectionProvider>(),
            services.GetRequiredService<IHttpClientFactory>(), services.GetRequiredService<ILogger<AppleTokens>>()));
        if (!enabled) return;
        _ = AppleClientSecret.Create(settings);
        builder.Services.AddAuthentication()
            .AddCookie(AppleLoginSettings.TemporaryScheme, options =>
            {
                options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
                options.SlidingExpiration = false;
                options.Cookie.Name = "joelitaire.apple";
                options.Cookie.Path = "/api/account/apple";
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            })
            .AddOAuth<OAuthOptions, AppleOAuthHandler>(AppleLoginSettings.Provider, options =>
            {
                options.ClientId = clientId!;
                options.ClientSecret = "generated-per-exchange";
                options.AuthorizationEndpoint = authorizationEndpoint;
                options.TokenEndpoint = tokenEndpoint;
                options.SignInScheme = AppleLoginSettings.TemporaryScheme;
                options.CallbackPath = AppleLoginSettings.CallbackPath;
                options.RemoteAuthenticationTimeout = TimeSpan.FromMinutes(5);
                options.SaveTokens = false;
                options.BackchannelHttpHandler = new HttpClientHandler { AllowAutoRedirect = false };
                options.Events.OnRemoteFailure = async context =>
                {
                    await context.HttpContext.SignOutAsync(AppleLoginSettings.TemporaryScheme);
                    context.HandleResponse();
                    context.Response.Redirect(AppleLoginSettings.FailedPage);
                };
            });
    }
}
