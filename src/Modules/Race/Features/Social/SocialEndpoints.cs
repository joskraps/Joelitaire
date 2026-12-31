using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Joelitaire.Foundations.Web;
using Mediator;

namespace Joelitaire.Modules.Race;

internal static class SocialEndpoints
{
    internal static void MapSocial(this WebApplication app)
    {
        var routes = app.MapGroup("/api/social").RequireAuthorization();
        routes.MapGet("/", (ClaimsPrincipal player, HttpResponse response, IMediator mediator, CancellationToken ct) =>
        {
            response.Headers.CacheControl = "private, no-store";
            return mediator.Send(new ReadSocialOverview(PlayerSession.UserId(player)), ct);
        });
        routes.MapGet("/search", async (string? username, ClaimsPrincipal player, HttpResponse response, IMediator mediator, CancellationToken ct) =>
        {
            response.Headers.CacheControl = "private, no-store";
            return ToHttpResult(await mediator.Send(new SearchSocialPlayer(PlayerSession.UserId(player), username), ct));
        }).RequireRateLimiting(AccountRateLimit.SocialSearch);
        routes.MapPost("/presence", async (ClaimsPrincipal player, IMediator mediator, CancellationToken ct) =>
            ToHttpResult(await mediator.Send(new RecordSocialPresence(PlayerSession.UserId(player)), ct)));
        routes.MapPost("/friends/{friend}/request", async (string friend, ClaimsPrincipal player, IMediator mediator,
            HttpContext context, AbuseAdmission admission, CancellationToken ct) =>
        {
            var owner = PlayerSession.UserId(player);
            if (friend.Length <= 450 && admission.CheckFriendRequest(context, owner, friend) is { } rejected)
                return rejected;
            return ToHttpResult(await mediator.Send(new RequestFriendship(owner, friend), ct));
        }).RequireRateLimiting(AccountRateLimit.SocialSend);
        routes.MapPost("/friends/{friend}/accept", async (string friend, ClaimsPrincipal player, IMediator mediator, CancellationToken ct) =>
            ToHttpResult(await mediator.Send(new ChangeFriendship(PlayerSession.UserId(player), friend, true), ct)));
        routes.MapDelete("/friends/{friend}", async (string friend, ClaimsPrincipal player, IMediator mediator, CancellationToken ct) =>
            ToHttpResult(await mediator.Send(new ChangeFriendship(PlayerSession.UserId(player), friend, false), ct)));
        routes.MapPost("/friends/{friend}/invite/{mode}", async (string friend, string mode, ClaimsPrincipal player, IMediator mediator, CancellationToken ct) =>
            ToHttpResult(await mediator.Send(new SendGameInvitation(PlayerSession.UserId(player), friend, mode), ct))).RequireRateLimiting(AccountRateLimit.SocialSend);
        routes.MapPost("/invitations/{id:guid}/accept", async (Guid id, ClaimsPrincipal player, IMediator mediator, CancellationToken ct) =>
            ToHttpResult(await mediator.Send(new RespondToGameInvitation(PlayerSession.UserId(player), id, true), ct)));
        routes.MapDelete("/invitations/{id:guid}", async (Guid id, ClaimsPrincipal player, IMediator mediator, CancellationToken ct) =>
            ToHttpResult(await mediator.Send(new RespondToGameInvitation(PlayerSession.UserId(player), id, false), ct)));
        routes.MapPost("/invitations/{id:guid}/open", async (Guid id, ClaimsPrincipal player, IMediator mediator, CancellationToken ct) =>
            ToHttpResult(await mediator.Send(new OpenGameInvitation(PlayerSession.UserId(player), id), ct)));
    }
    private static IResult ToHttpResult(SocialOutcome outcome) => outcome.Kind switch
    {
        SocialOutcomeKind.Ok => Results.Ok(outcome.Payload),
        SocialOutcomeKind.NoContent => Results.NoContent(),
        SocialOutcomeKind.NotFound => Results.NotFound(),
        SocialOutcomeKind.BadRequest => Results.BadRequest(outcome.Payload),
        SocialOutcomeKind.Conflict => Results.Conflict(outcome.Payload),
        SocialOutcomeKind.RateLimited => Results.StatusCode(StatusCodes.Status429TooManyRequests),
        _ => throw new ArgumentOutOfRangeException(nameof(outcome))
    };
}
