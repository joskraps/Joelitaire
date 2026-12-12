using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Joelitaire.Foundations.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Joelitaire.Modules.Race.Tests;

public sealed class ExhibitionAvailabilityTests
{
    [Fact]
    public async Task Disabled_mode_rejects_authenticated_lobby_and_bot_start_requests()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Configuration["RaceLobbyPreview"] = "true";
        builder.Configuration["GameModes:SameDealRace"] = "false";
        builder.Services.AddAuthorization();
        builder.AddJoelitaireWeb();
        var race = new RaceModule();
        race.Add(builder);
        await using var app = builder.Build();
        app.Use(async (context, next) =>
        {
            context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "player")], "test"));
            await next(context);
        });
        app.UseAuthorization();
        app.MapRaceLobby();
        app.MapBotMatches();

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        await app.StartAsync(timeout.Token);
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var lobby = await client.PostAsJsonAsync("/api/race/rooms/", new { }, timeout.Token);
        using var bot = await client.PostAsJsonAsync("/api/race/bot/",
            new { drawCount = 1, difficulty = "quick" }, timeout.Token);
        Assert.Equal(HttpStatusCode.NotFound, lobby.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, bot.StatusCode);
    }
}
