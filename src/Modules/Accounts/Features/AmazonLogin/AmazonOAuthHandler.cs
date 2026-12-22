using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace Joelitaire.Modules.Accounts;

internal sealed class AmazonOAuthHandler(IOptionsMonitor<OAuthOptions> options, ILoggerFactory logger,
    UrlEncoder encoder, AmazonLoginSettings settings) : OAuthHandler<OAuthOptions>(options, logger, encoder)
{
    public override Task<bool> ShouldHandleRequestAsync() =>
        settings.IsAvailable(Request) ? base.ShouldHandleRequestAsync() : Task.FromResult(false);

    protected override async Task<AuthenticationTicket> CreateTicketAsync(ClaimsIdentity identity,
        AuthenticationProperties properties, OAuthTokenResponse tokens)
    {
        try
        {
            var token = tokens.AccessToken!;
            // Amazon documents tokeninfo with an encoded query token. Keep this exchange on the server.
            using var tokenInfoResponse = await Backchannel.GetAsync(QueryHelpers.AddQueryString(
                "https://api.amazon.com/auth/o2/tokeninfo", "access_token", token), Context.RequestAborted);
            tokenInfoResponse.EnsureSuccessStatusCode();
            using var tokenInfo = JsonDocument.Parse(await tokenInfoResponse.Content.ReadAsStringAsync(Context.RequestAborted));
            if (ReadString(tokenInfo.RootElement, "aud") != Options.ClientId)
                throw new AuthenticationFailureException("Amazon returned a token for another application.");

            using var request = new HttpRequestMessage(HttpMethod.Get, Options.UserInformationEndpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var profileResponse = await Backchannel.SendAsync(request, Context.RequestAborted);
            profileResponse.EnsureSuccessStatusCode();
            using var profile = JsonDocument.Parse(await profileResponse.Content.ReadAsStringAsync(Context.RequestAborted));
            var subject = ReadString(profile.RootElement, "user_id");
            if (string.IsNullOrWhiteSpace(subject) || subject.Length > 128 ||
                subject != ReadString(tokenInfo.RootElement, "user_id"))
                throw new AuthenticationFailureException("Amazon could not verify the account identifier.");

            identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, subject, ClaimValueTypes.String, ClaimsIssuer));
            return new AuthenticationTicket(new ClaimsPrincipal(identity), properties, Scheme.Name);
        }
        catch (Exception error) when (error is HttpRequestException or JsonException ||
            error is OperationCanceledException && !Context.RequestAborted.IsCancellationRequested)
        {
            // Avoid including the backchannel URI or provider token in error logging.
            throw new AuthenticationFailureException("Could not verify Amazon sign-in.");
        }
    }

    private static string? ReadString(JsonElement value, string name) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var property) &&
        property.ValueKind == JsonValueKind.String ? property.GetString() : null;
}
