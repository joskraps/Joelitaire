using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;

namespace Joelitaire.Modules.Accounts;

internal static class GoogleLoginRegistration
{
    internal static void AddGoogleLogin(this WebApplicationBuilder builder)
    {
        var config = builder.Configuration.GetSection("Authentication:Google");
        var authorizationEndpoint = ProviderEndpoint.Read(config, "AuthorizationEndpoint", GoogleDefaults.AuthorizationEndpoint);
        var tokenEndpoint = ProviderEndpoint.Read(config, "TokenEndpoint", GoogleDefaults.TokenEndpoint);
        var userInformationEndpoint = ProviderEndpoint.Read(config, "UserInformationEndpoint", GoogleDefaults.UserInformationEndpoint);
        var clientId = config["ClientId"];
        var secret = config["ClientSecret"];
        var configured = config.GetValue("Enabled", true) &&
            !string.IsNullOrWhiteSpace(clientId) && !string.IsNullOrWhiteSpace(secret);
        Uri? origin = null;
        if (configured && (!Uri.TryCreate(config["Origin"], UriKind.Absolute, out origin) ||
            origin.Scheme != Uri.UriSchemeHttps || origin.PathAndQuery != "/" ||
            origin.Fragment.Length != 0 || origin.UserInfo.Length != 0))
            throw new InvalidOperationException("Configure Authentication:Google:Origin as an HTTPS app origin.");

        builder.Services.AddSingleton(new GoogleLoginSettings(origin));
        if (!configured)
            return;

        builder.Services.AddAuthentication()
            .AddCookie(GoogleLoginSettings.TemporaryScheme, options =>
            {
                options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
                options.SlidingExpiration = false;
                options.Cookie.Name = "joelitaire.google";
                options.Cookie.Path = "/api/account/google";
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            })
            .AddGoogle(GoogleLoginSettings.Provider, options =>
            {
                options.ClientId = clientId!;
                options.AuthorizationEndpoint = authorizationEndpoint;
                options.TokenEndpoint = tokenEndpoint;
                options.UserInformationEndpoint = userInformationEndpoint;
                options.ClientSecret = secret!;
                options.SignInScheme = GoogleLoginSettings.TemporaryScheme;
                options.CallbackPath = GoogleLoginSettings.CallbackPath;
                options.RemoteAuthenticationTimeout = TimeSpan.FromMinutes(5);
                options.SaveTokens = false;
                options.BackchannelHttpHandler = new HttpClientHandler { AllowAutoRedirect = false };
                options.ClaimActions.MapJsonKey(GoogleLoginSettings.VerifiedEmailClaim, "email_verified");
                options.Events.OnRemoteFailure = context =>
                {
                    context.HandleResponse();
                    context.Response.Redirect(GoogleLoginSettings.FailedPage);
                    return Task.CompletedTask;
                };
            });
    }
}
