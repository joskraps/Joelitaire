using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using Joelitaire.Foundations.Mailing;
using Microsoft.AspNetCore.Authentication.Google;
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
    private readonly Dictionary<string, string?> startup;
    private readonly WebApplicationFactory<Joelitaire.Api.ApiAssembly> factory;

    internal AccountTestProviders(ApiFixture fixture, string email, bool requireEmail = false, bool enableGoogle = true, bool enablePendingProviders = false, TimeSpan? tokenLifespan = null, string? signingKey = null)
    {
        backchannel = new HttpClient(new GoogleBackchannel(email));
        startup = new Dictionary<string, string?>
        {
            ["Authentication__Google__Enabled"] = enableGoogle ? "true" : "false",
            ["Authentication__Apple__Enabled"] = enablePendingProviders ? "true" : "false",
            ["Authentication__Amazon__Enabled"] = enablePendingProviders ? "true" : "false",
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
                services.AddSingleton<IMailService>(Mail);
                if (tokenLifespan is { } lifespan)
                    services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = lifespan);
                services.PostConfigure<GoogleOptions>("Google", options => options.Backchannel = backchannel);
            });
        });
    }

    internal TestMailbox Mail { get; } = new();

    internal HttpClient CreateClient()
    {
        // These options are read before the minimal host applies test overrides.
        // The API collection runs serially, and the shell is restored after host creation.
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

    public void Dispose()
    {
        factory.Dispose();
        backchannel.Dispose();
    }

    internal sealed class TestMailbox : IMailService
    {
        private readonly ConcurrentDictionary<string, MailMessage> delivered = new(StringComparer.OrdinalIgnoreCase);

        internal bool FailDelivery { get; set; }

        public Task SendAsync(MailMessage message, CancellationToken cancellation = default)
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
}
