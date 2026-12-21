using System.Security.Claims;
using Joelitaire.Foundations.Security;

namespace Joelitaire.Modules.Race;

internal static class SocialEndpoints
{
    internal static void MapSocial(this WebApplication app)
    {
        var routes = app.MapGroup("/api/social").RequireAuthorization();
        routes.MapGet("/", (ClaimsPrincipal player, HttpResponse response, SocialStore store, CancellationToken ct) =>
        {
            response.Headers.CacheControl = "private, no-store";
            return store.ReadAsync(PlayerSession.UserId(player), ct);
        });
        routes.MapGet("/search", (string? username, ClaimsPrincipal player, HttpResponse response, SocialStore store) =>
        {
            response.Headers.CacheControl = "private, no-store";
            return store.SearchAsync(PlayerSession.UserId(player), username);
        });
        routes.MapPost("/presence", (ClaimsPrincipal player, SocialStore store, CancellationToken ct) =>
            store.PresenceAsync(PlayerSession.UserId(player), ct));
        routes.MapPost("/friends/{friend}/request", (string friend, ClaimsPrincipal player, SocialStore store, CancellationToken ct) =>
            store.RequestAsync(PlayerSession.UserId(player), friend, ct));
        routes.MapPost("/friends/{friend}/accept", (string friend, ClaimsPrincipal player, SocialStore store, CancellationToken ct) =>
            store.ChangeFriendAsync(PlayerSession.UserId(player), friend, true, ct));
        routes.MapDelete("/friends/{friend}", (string friend, ClaimsPrincipal player, SocialStore store, CancellationToken ct) =>
            store.ChangeFriendAsync(PlayerSession.UserId(player), friend, false, ct));
        routes.MapPost("/friends/{friend}/invite/{mode}", (string friend, string mode, ClaimsPrincipal player, SocialStore store, CancellationToken ct) =>
            store.SendInviteAsync(PlayerSession.UserId(player), friend, mode, ct));
        routes.MapPost("/invitations/{id:guid}/accept", (Guid id, ClaimsPrincipal player, SocialStore store, CancellationToken ct) =>
            store.RespondAsync(PlayerSession.UserId(player), id, true, ct));
        routes.MapDelete("/invitations/{id:guid}", (Guid id, ClaimsPrincipal player, SocialStore store, CancellationToken ct) =>
            store.RespondAsync(PlayerSession.UserId(player), id, false, ct));
        routes.MapPost("/invitations/{id:guid}/open", (Guid id, ClaimsPrincipal player, SocialStore store, CancellationToken ct) =>
            store.OpenAsync(PlayerSession.UserId(player), id, ct));
    }
}
