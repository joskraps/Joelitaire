using System.Security.Cryptography;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using Joelitaire.Foundations.Mailing;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;

namespace Joelitaire.Integration.Tests;

internal sealed class AccountTestProviders : IDisposable
{
    private const string Origin = "https://joelitaire.test";
    private readonly HttpClient backchannel;
    private readonly AmazonBackchannel amazonHandler = new();
    private readonly HttpClient amazonBackchannel;
    private readonly AppleBackchannel appleHandler = new();
    private readonly HttpClient appleBackchannel;
    private readonly Dictionary<string, string?> startup;
    private readonly WebApplicationFactory<Joelitaire.Api.ApiAssembly> factory;

    internal AccountTestProviders(ApiFixture fixture, string email, bool requireEmail = false, bool enableGoogle = true, bool enablePendingProviders = false, TimeSpan? tokenLifespan = null, string? signingKey = null, bool enableAmazon = false, bool enableApple = false, bool disableApple = false)
    {
        backchannel = new HttpClient(new GoogleBackchannel(email));
        amazonBackchannel = new HttpClient(amazonHandler);
        appleBackchannel = new HttpClient(appleHandler);
        using var appleKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        appleHandler.ClientPublicKey = appleKey.ExportSubjectPublicKeyInfo();
        startup = new Dictionary<string, string?>
        {
            ["Authentication__Google__Enabled"] = enableGoogle ? "true" : "false",
            ["Authentication__Apple__Enabled"] = !disableApple && (enableApple || enablePendingProviders) ? "true" : "false",
            ["Authentication__Apple__ClientId"] = enableApple ? "joelitaire.test.apple" : "",
            ["Authentication__Apple__TeamId"] = enableApple ? "TESTTEAM" : "",
            ["Authentication__Apple__KeyId"] = enableApple ? "TESTKEY" : "",
            ["Authentication__Apple__PrivateKey"] = enableApple ? appleKey.ExportPkcs8PrivateKeyPem() : "",
            ["Authentication__Apple__Origin"] = enableApple ? Origin : "",
            ["Authentication__Amazon__Enabled"] = enableAmazon || enablePendingProviders ? "true" : "false",
            ["Authentication__Amazon__ClientId"] = enableAmazon ? "joelitaire-test-amazon-client" : "",
            ["Authentication__Amazon__ClientSecret"] = enableAmazon ? "joelitaire-test-amazon-secret" : "",
            ["Authentication__Amazon__Origin"] = enableAmazon ? Origin : "",
            ["Authentication__Google__ClientId"] = "joelitaire-test-oauth-client",
            ["Authentication__Google__ClientSecret"] = "joelitaire-test-oauth-secret",
            ["Authentication__Google__Origin"] = Origin,
            ["Accounts__EmailConfirmation__Origin"] = requireEmail ? Origin : null,
            ["Auth__SigningKey"] = signingKey,
        };
        factory = fixture.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IEmailDelivery>(Mail);
                if (tokenLifespan is { } lifespan)
                    services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = lifespan);
                services.PostConfigure<GoogleOptions>("Google", options => options.Backchannel = backchannel);
                services.PostConfigure<OAuthOptions>("Amazon", options => options.Backchannel = amazonBackchannel);
                services.PostConfigure<OAuthOptions>("Apple", options => options.Backchannel = appleBackchannel);
                services.AddHttpClient("AppleRevocation").ConfigurePrimaryHttpMessageHandler(() => appleHandler);
            });
        });
    }

    internal TestMailbox Mail { get; } = new();
    internal string? AmazonVerifier => amazonHandler.CodeVerifier;
    internal string? AppleRevokedToken => appleHandler.RevokedToken;
    internal bool AppleRevocationFails { get => appleHandler.FailRevocation; set => appleHandler.FailRevocation = value; }

    internal HttpClient CreateClient()
    {
        // These options are read before the minimal host applies test overrides.
        lock (ApiFixture.StartupEnvironment)
        {
            var previous = startup.Keys.ToDictionary(key => key, Environment.GetEnvironmentVariable);
            try
            {
                foreach (var (key, value) in startup)
                    Environment.SetEnvironmentVariable(key, value);
                var client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    BaseAddress = new Uri(Origin),
                    AllowAutoRedirect = false,
                });
                client.DefaultRequestHeaders.Add("X-Joelitaire-Request", "1");
                TestClientAddressFilter.Assign(client);
                return client;
            }
            finally
            {
                foreach (var (key, value) in previous)
                    Environment.SetEnvironmentVariable(key, value);
            }
        }
    }

    public void Dispose()
    {
        factory.Dispose();
        backchannel.Dispose();
        amazonBackchannel.Dispose();
        appleBackchannel.Dispose();
    }

    internal sealed class TestMailbox : IEmailDelivery
    {
        private readonly ConcurrentDictionary<string, MailMessage> delivered = new(StringComparer.OrdinalIgnoreCase);

        internal bool FailDelivery { get; set; }

        public Task DeliverAsync(MailMessage message, CancellationToken cancellation)
        {
            if (FailDelivery) throw new IOException("Simulated SMTP failure.");
            delivered[message.To] = message;
            return Task.CompletedTask;
        }

        internal bool HasReset(string email) =>
            delivered.TryGetValue(email, out var message) && message.Subject == "Reset your Joelitaire password";

        internal IReadOnlyDictionary<string, Microsoft.Extensions.Primitives.StringValues> Confirmation(string email) =>
            ReadLink(email, "#confirm-email");

        internal IReadOnlyDictionary<string, Microsoft.Extensions.Primitives.StringValues> Reset(string email) =>
            ReadLink(email, "#reset-password");

        private IReadOnlyDictionary<string, Microsoft.Extensions.Primitives.StringValues> ReadLink(string email, string route)
        {
            var content = WebUtility.HtmlDecode(delivered[email].Html);
            var marker = content.IndexOf(route + "?", StringComparison.Ordinal) + route.Length;
            var end = content.IndexOf('"', marker);
            return QueryHelpers.ParseQuery(content[marker..end]);
        }
    }

    private sealed class GoogleBackchannel(string email) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellation)
        {
            if (request.Method == HttpMethod.Post)
            {
                var submitted = await request.Content!.ReadAsStringAsync(cancellation);
                var subject = QueryHelpers.ParseQuery(submitted)["code"].ToString();
                return new(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new { access_token = subject, token_type = "Bearer", expires_in = 3600 }),
                };
            }

            var subjectId = request.Headers.Authorization?.Parameter;
            return new(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { sub = subjectId, id = subjectId, email, email_verified = true, name = "Test player" }),
            };
        }
    }

    private sealed class AmazonBackchannel : HttpMessageHandler
    {
        internal string? CodeVerifier { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellation)
        {
            if (request.Method == HttpMethod.Post)
            {
                var fields = QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync(cancellation));
                Xunit.Assert.Equal("joelitaire-test-amazon-client", fields["client_id"].ToString());
                Xunit.Assert.Equal("https://joelitaire.test/api/account/amazon/callback", fields["redirect_uri"].ToString());
                CodeVerifier = fields["code_verifier"].ToString();
                var code = fields["code"].ToString();
                return new(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new { access_token = "Atza|" + code, token_type = "bearer", expires_in = 3600, refresh_token = "test-discarded-refresh" }),
                };
            }
            if (request.RequestUri!.AbsolutePath == "/auth/o2/tokeninfo")
            {
                var token = QueryHelpers.ParseQuery(request.RequestUri.Query)["access_token"].ToString();
                var subject = token["Atza|".Length..];
                if (subject == "provider-unavailable") return new(HttpStatusCode.ServiceUnavailable);
                return new(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new { aud = subject.StartsWith("wrong-audience") ? "wrong-client" : "joelitaire-test-amazon-client", user_id = subject }),
                };
            }
            Xunit.Assert.Equal("/user/profile", request.RequestUri.AbsolutePath);
            Xunit.Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            var profileSubject = request.Headers.Authorization!.Parameter!["Atza|".Length..];
            return new(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { user_id = profileSubject.StartsWith("wrong-subject") ? "different" : profileSubject.StartsWith("missing-subject") ? null : profileSubject }),
            };
        }
    }
    private sealed class AppleBackchannel : HttpMessageHandler
    {
        private readonly RSA signingKey = RSA.Create(2048);
        internal string? RevokedToken { get; private set; }
        internal bool FailRevocation { get; set; }
        internal byte[] ClientPublicKey { get; set; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Xunit.Assert.Equal("appleid.apple.com", request.RequestUri!.Host);
            if (request.RequestUri.AbsolutePath == "/auth/keys")
            {
                var publicKey = signingKey.ExportParameters(false);
                return new(HttpStatusCode.OK) { Content = JsonContent.Create(new { keys = new[] { new { kty = "RSA", kid = "apple-test-key", alg = "RS256", n = Base64UrlEncoder.Encode(publicKey.Modulus), e = Base64UrlEncoder.Encode(publicKey.Exponent) } } }) };
            }
            var fields = QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync(cancellationToken));
            Xunit.Assert.Equal("joelitaire.test.apple", fields["client_id"].ToString());
            var secret = new JwtSecurityTokenHandler().ReadJwtToken(fields["client_secret"].ToString());
            Xunit.Assert.Equal("ES256", secret.Header.Alg);
            Xunit.Assert.Equal("TESTKEY", secret.Header.Kid);
            Xunit.Assert.Equal("TESTTEAM", secret.Issuer);
            Xunit.Assert.Equal("joelitaire.test.apple", secret.Subject);
            Xunit.Assert.True(secret.Payload.IssuedAt > DateTime.UtcNow.AddMinutes(-1));
            using var clientPublicKey = ECDsa.Create();
            clientPublicKey.ImportSubjectPublicKeyInfo(ClientPublicKey, out _);
            new JwtSecurityTokenHandler().ValidateToken(fields["client_secret"].ToString(), new TokenValidationParameters
            {
                ValidIssuer = "TESTTEAM", ValidAudience = "https://appleid.apple.com",
                IssuerSigningKey = new ECDsaSecurityKey(clientPublicKey) { KeyId = "TESTKEY", CryptoProviderFactory = new() { CacheSignatureProviders = false } },
                ValidAlgorithms = [SecurityAlgorithms.EcdsaSha256], ValidateIssuerSigningKey = true,
            }, out _);
            if (request.RequestUri.AbsolutePath == "/auth/revoke")
            {
                RevokedToken = fields["token"].ToString();
                Xunit.Assert.Equal("refresh_token", fields["token_type_hint"].ToString());
                return new(FailRevocation ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK);
            }
            Xunit.Assert.Equal("/auth/token", request.RequestUri.AbsolutePath);
            Xunit.Assert.Equal("authorization_code", fields["grant_type"].ToString());
            Xunit.Assert.Equal("https://joelitaire.test/api/account/apple/callback", fields["redirect_uri"].ToString());
            var code = fields["code"].ToString().Split('|');
            var subject = code[0];
            if (subject == "provider-unavailable") return new(HttpStatusCode.BadRequest);
            using var otherKey = RSA.Create(2048);
            var rsa = new RsaSecurityKey(subject == "bad-signature" ? otherKey : signingKey) { KeyId = "apple-test-key", CryptoProviderFactory = new() { CacheSignatureProviders = false } };
            var now = DateTime.UtcNow;
            var jwt = new JwtSecurityToken(subject == "bad-issuer" ? "https://other.example" : "https://appleid.apple.com",
                subject == "bad-audience" ? "other" : "joelitaire.test.apple",
                [new("sub", subject == "missing-subject" ? "" : subject), new("nonce", subject == "bad-nonce" ? "wrong" : code[1]), new("email", "private-relay@example.test")],
                now.AddMinutes(-5), subject == "expired" ? now.AddMinutes(-2) : now.AddMinutes(5), new SigningCredentials(rsa, SecurityAlgorithms.RsaSha256));
            return new(HttpStatusCode.OK) { Content = JsonContent.Create(new { access_token = "access", refresh_token = "refresh-" + subject, id_token = new JwtSecurityTokenHandler().WriteToken(jwt), token_type = "Bearer" }) };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) signingKey.Dispose();
            base.Dispose(disposing);
        }
    }
}
