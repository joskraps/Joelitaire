using Joelitaire.Foundations.Web;
using Microsoft.AspNetCore.RateLimiting;

namespace Joelitaire.Modules.Race;

internal static class RaceRateLimits
{
    internal const string SocialSearch = "social-search";
    internal const string SocialSend = "social-send";
    internal const string RankedQueue = "ranked-queue";
    internal const string RoomAdmission = "room-admission";

    internal static void AddRaceRateLimits(this IServiceCollection services)
    {
        services.AddSingleton<FriendRequestAdmission>();
        services.Configure<RateLimiterOptions>(options =>
        {
            var window = TimeSpan.FromMinutes(1);
            options.AddPolicy(SocialSearch, context => WebRateLimits.FixedWindow(WebRateLimits.PlayerKey(context), 30, window));
            options.AddPolicy(SocialSend, context => WebRateLimits.FixedWindow(WebRateLimits.PlayerKey(context), 20, window));
            options.AddPolicy(RankedQueue, context => WebRateLimits.FixedWindow(WebRateLimits.PlayerKey(context), 20, window));
            options.AddPolicy(RoomAdmission, context => WebRateLimits.FixedWindow(WebRateLimits.PlayerKey(context), 20, window));
        });
    }
}
