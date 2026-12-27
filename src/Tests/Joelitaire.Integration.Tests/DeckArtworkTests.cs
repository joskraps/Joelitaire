using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Joelitaire.Integration.Tests;

[Collection(ApiCollection.Name)]
public sealed class DeckArtworkTests(ApiFixture fixture)
{
    private static readonly string[] DeckIds = ["gilded-hour", "moss-and-moon", "signal-city", "dust-meridian",
        "midnight-seance", "pelagic-atlas", "orbit-59", "petal-parade", "dojo-dawn", "concrete-rules"];

    [SqlServerFact]
    public async Task Artwork_requires_the_signed_in_accounts_current_supporter_grant()
    {
        var directory = Directory.CreateTempSubdirectory("joelitaire-deck-test-");
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aN1sAAAAASUVORK5CYII=");
        try
        {
            foreach (var deckId in DeckIds)
                await File.WriteAllBytesAsync(Path.Combine(directory.FullName, $"{deckId}-back.png"), png);
            await File.WriteAllBytesAsync(Path.Combine(directory.FullName, "pelagic-atlas-queen-hearts.png"), png);

            using var host = fixture.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?> { ["DeckArtwork:Directory"] = directory.FullName })));
            await VerifyAccessAsync(host, directory.FullName, png);
        }
        finally
        {
            foreach (var file in directory.EnumerateFiles())
                file.Delete();
            directory.Delete();
        }
    }

    private static async Task VerifyAccessAsync(WebApplicationFactory<Joelitaire.Api.ApiAssembly> host, string directory, byte[] png)
    {
        const string route = "/api/account/deck-themes";
        const string back = route + "/pelagic-atlas/back";
        const string face = route + "/pelagic-atlas/queen-hearts";
        using var supporter = PlayerClient(host);
        using var freePlayer = PlayerClient(host);

        await supporter.GetAsync(back).StatusAsync(HttpStatusCode.Unauthorized);
        await supporter.GetAsync(face).StatusAsync(HttpStatusCode.Unauthorized);
        var username = "supporter_" + Guid.NewGuid().ToString("N")[..12];
        await supporter.RegisterAsync(username);
        await freePlayer.RegisterAsync("free_" + Guid.NewGuid().ToString("N")[..12]);

        var session = await (await supporter.GetAsync("/api/account/session")).JsonAsync();
        Assert.False(session.GetProperty("supporterPack").GetBoolean());
        await supporter.GetAsync(back).StatusAsync(HttpStatusCode.Forbidden);
        await supporter.GetAsync(route + "/unknown/back").StatusAsync(HttpStatusCode.NotFound);

        await using var scope = host.Services.CreateAsyncScope();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var account = Assert.IsType<IdentityUser>(await manager.FindByNameAsync(username));
        var grant = new Claim("joelitaire:supporter_pack", "illustrated_decks");
        Assert.True((await manager.AddClaimAsync(account, grant)).Succeeded);

        session = await (await supporter.GetAsync("/api/account/session")).JsonAsync();
        Assert.True(session.GetProperty("supporterPack").GetBoolean());
        await freePlayer.GetAsync(back + "?accountId=" + account.Id).StatusAsync(HttpStatusCode.Forbidden);
        await freePlayer.GetAsync(face).StatusAsync(HttpStatusCode.Forbidden);
        await freePlayer.GetAsync("/deck-themes/pelagic-atlas-back.png").StatusAsync(HttpStatusCode.NotFound);

        foreach (var deckId in DeckIds)
        {
            using var artwork = await supporter.GetAsync($"{route}/{deckId}/back");
            Assert.Equal(HttpStatusCode.OK, artwork.StatusCode);
            Assert.Equal("image/png", artwork.Content.Headers.ContentType?.MediaType);
            Assert.True(artwork.Headers.CacheControl is { Private: true, NoStore: true });
            Assert.Equal(png, await artwork.Content.ReadAsByteArrayAsync());
        }
        File.Delete(Path.Combine(directory, "signal-city-back.png"));
        await supporter.GetAsync(route + "/signal-city/back").StatusAsync(HttpStatusCode.NotFound);
        using var queen = await supporter.GetAsync(face);
        Assert.Equal(HttpStatusCode.OK, queen.StatusCode);
        Assert.Equal(png, await queen.Content.ReadAsByteArrayAsync());
        await supporter.GetAsync(route + "/pelagic-atlas/queen-unknown").StatusAsync(HttpStatusCode.NotFound);
        await supporter.GetAsync(route + "/pelagic-atlas/king-hearts").StatusAsync(HttpStatusCode.NotFound);

        Assert.True((await manager.RemoveClaimAsync(account, grant)).Succeeded);
        await supporter.GetAsync(back).StatusAsync(HttpStatusCode.Forbidden);
    }

    private static HttpClient PlayerClient(WebApplicationFactory<Joelitaire.Api.ApiAssembly> host)
    {
        var client = host.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://joelitaire.test"),
            AllowAutoRedirect = false,
        });
        client.DefaultRequestHeaders.Add("X-Joelitaire-Request", "1");
        TestClientAddressFilter.Assign(client);
        return client;
    }
}
