using Joelitaire.Modules.Accounts;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace Joelitaire.Integration.Tests;

public sealed class ProviderConfigurationTests
{
    [Theory]
    [InlineData("Authentication:Google:TokenEndpoint", "http://oauth2.googleapis.com/token")]
    [InlineData("Authentication:Amazon:TokenInfoEndpoint", "https://api.amazon.com.example.test/token")]
    [InlineData("Authentication:Apple:KeysEndpoint", "https://appleid.apple.com:8443/auth/keys")]
    [InlineData("Authentication:Apple:RevocationEndpoint", "https://appleid.apple.com/auth/revoke?value=1")]
    public void Invalid_provider_endpoints_are_rejected_during_registration(string key, string value)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration[key] = value;

        var error = Assert.Throws<InvalidOperationException>(() => new AccountsModule().Add(builder));

        Assert.Contains(key, error.Message);
    }

    [Fact]
    public async Task Configured_amazon_urls_reach_oauth_options()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration["Authentication:Amazon:Enabled"] = "true";
        builder.Configuration["Authentication:Amazon:Origin"] = "https://joelitaire.example.test";
        builder.Configuration["Authentication:Amazon:ClientId"] = "test-client";
        builder.Configuration["Authentication:Amazon:ClientSecret"] = "test-secret";
        builder.Configuration["Authentication:Amazon:AuthorizationEndpoint"] = "https://www.amazon.com/test/authorize";
        builder.Configuration["Authentication:Amazon:TokenEndpoint"] = "https://api.amazon.com/test/token";
        builder.Configuration["Authentication:Amazon:UserInformationEndpoint"] = "https://api.amazon.com/test/profile";
        new AccountsModule().Add(builder);
        await using var app = builder.Build();

        var options = app.Services.GetRequiredService<IOptionsMonitor<OAuthOptions>>().Get("Amazon");
        Assert.Equal("https://www.amazon.com/test/authorize", options.AuthorizationEndpoint);
        Assert.Equal("https://api.amazon.com/test/token", options.TokenEndpoint);
        Assert.Equal("https://api.amazon.com/test/profile", options.UserInformationEndpoint);
        Assert.Equal("/api/account/amazon/callback", options.CallbackPath.Value);
    }
}
