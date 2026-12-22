using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Joelitaire.Modules.Accounts;

internal sealed class AppleOAuthHandler(IOptionsMonitor<OAuthOptions> options, ILoggerFactory logger,
    UrlEncoder encoder, AppleLoginSettings settings) : OAuthHandler<OAuthOptions>(options, logger, encoder)
{
    private const string NonceKey = "appleNonce";

    public override Task<bool> ShouldHandleRequestAsync() =>
        settings.IsAvailable(Request) ? base.ShouldHandleRequestAsync() : Task.FromResult(false);

    protected override string BuildChallengeUrl(AuthenticationProperties properties, string redirectUri)
    {
        var nonce = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        properties.Items[NonceKey] = nonce;
        return QueryHelpers.AddQueryString(base.BuildChallengeUrl(properties, redirectUri), new Dictionary<string, string?>
        {
            ["nonce"] = nonce,
            ["response_mode"] = "query",
        });
    }

    protected override async Task<OAuthTokenResponse> ExchangeCodeAsync(OAuthCodeExchangeContext context)
    {
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = Options.ClientId,
            ["client_secret"] = AppleClientSecret.Create(settings),
            ["grant_type"] = "authorization_code",
            ["code"] = context.Code,
            ["redirect_uri"] = context.RedirectUri,
        });
        using var response = await Backchannel.PostAsync(Options.TokenEndpoint, content, Context.RequestAborted);
        if (!response.IsSuccessStatusCode)
            return OAuthTokenResponse.Failed(new AuthenticationFailureException("Apple rejected the authorization code."));
        return OAuthTokenResponse.Success(JsonDocument.Parse(await response.Content.ReadAsStringAsync(Context.RequestAborted)));
    }

    protected override async Task<AuthenticationTicket> CreateTicketAsync(ClaimsIdentity identity,
        AuthenticationProperties properties, OAuthTokenResponse tokens)
    {
        try
        {
            var jwt = tokens.Response!.RootElement.GetProperty("id_token").GetString();
            var keys = new JsonWebKeySet(await Backchannel.GetStringAsync(AppleLoginSettings.Issuer + "/auth/keys", Context.RequestAborted));
            var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
            var principal = handler.ValidateToken(jwt, new TokenValidationParameters
            {
                ValidIssuer = AppleLoginSettings.Issuer,
                ValidAudience = Options.ClientId,
                IssuerSigningKeys = keys.GetSigningKeys(),
                ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
                ValidateIssuerSigningKey = true,
                ClockSkew = TimeSpan.FromSeconds(30),
            }, out _);
            var subject = principal.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(subject) || subject.Length > 128 ||
                !properties.Items.Remove(NonceKey, out var nonce) || string.IsNullOrEmpty(nonce) ||
                nonce != principal.FindFirstValue("nonce") || string.IsNullOrEmpty(tokens.RefreshToken))
                throw new AuthenticationFailureException("Apple could not verify the account identifier.");

            identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, subject, ClaimValueTypes.String, ClaimsIssuer));
            properties.Items[AppleTokens.RefreshTokenKey] = tokens.RefreshToken;
            return new AuthenticationTicket(new ClaimsPrincipal(identity), properties, Scheme.Name);
        }
        catch (Exception error) when (error is HttpRequestException or JsonException or SecurityTokenException or ArgumentException or KeyNotFoundException or InvalidOperationException ||
            error is OperationCanceledException && !Context.RequestAborted.IsCancellationRequested)
        {
            throw new AuthenticationFailureException("Could not verify Apple sign-in.");
        }
    }
}
