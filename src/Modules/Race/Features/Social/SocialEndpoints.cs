using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Joelitaire.Foundations.Web;

namespace Joelitaire.Modules.Race;

internal static class SocialEndpoints
{
    internal static void MapSocial(this WebApplication app)
    {
        var routes = app.MapGroup("/api/social").RequireAuthorization();
        routes.MapGet("/", (ClaimsPrincipal player, HttpResponse response, SocialOverviewReader store, CancellationToken ct) =>
        {
            response.Headers.CacheControl = "private, no-store";
            return store.ReadAsync(PlayerSession.UserId(player), ct);
        });
        routes.MapGet("/search", (string? username, ClaimsPrincipal player, HttpResponse response, FriendshipStore store) =>
        {
            response.Headers.CacheControl = "private, no-store";
            return store.SearchAsync(PlayerSession.UserId(player), username);
        }).RequireRateLimiting(AccountRateLimit.SocialSearch);
        routes.MapPost("/presence", (ClaimsPrincipal player, SocialPresenceStore store, CancellationToken ct) =>
            store.PresenceAsync(PlayerSession.UserId(player), ct));
        routes.MapPost("/friends/{friend}/request", async (string friend, ClaimsPrincipal player, FriendshipStore store,
            HttpContext context, AbuseAdmission admission, CancellationToken ct) =>
        {
            var owner = PlayerSession.UserId(player);
            if (friend.Length <= 450 && admission.CheckFriendRequest(context, owner, friend) is { } rejected)
                return rejected;
            return await store.RequestAsync(owner, friend, ct);
        }).RequireRateLimiting(AccountRateLimit.SocialSend);
        routes.MapPost("/friends/{friend}/accept", (string friend, ClaimsPrincipal player, FriendshipStore store, CancellationToken ct) =>
            store.ChangeFriendAsync(PlayerSession.UserId(player), friend, true, ct));
        routes.MapDelete("/friends/{friend}", (string friend, ClaimsPrincipal player, FriendshipStore store, CancellationToken ct) =>
            store.ChangeFriendAsync(PlayerSession.UserId(player), friend, false, ct));
        routes.MapPost("/friends/{friend}/invite/{mode}", (string friend, string mode, ClaimsPrincipal player, GameInvitationStore store, CancellationToken ct) =>
            store.SendInviteAsync(PlayerSession.UserId(player), friend, mode, ct)).RequireRateLimiting(AccountRateLimit.SocialSend);
        routes.MapPost("/invitations/{id:guid}/accept", (Guid id, ClaimsPrincipal player, GameInvitationStore store, CancellationToken ct) =>
            store.RespondAsync(PlayerSession.UserId(player), id, true, ct));
        routes.MapDelete("/invitations/{id:guid}", (Guid id, ClaimsPrincipal player, GameInvitationStore store, CancellationToken ct) =>
            store.RespondAsync(PlayerSession.UserId(player), id, false, ct));
        routes.MapPost("/invitations/{id:guid}/open", (Guid id, ClaimsPrincipal player, GameInvitationStore store, CancellationToken ct) =>
            store.OpenAsync(PlayerSession.UserId(player), id, ct));
    }
}
