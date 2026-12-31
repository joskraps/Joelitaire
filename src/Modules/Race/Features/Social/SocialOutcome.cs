namespace Joelitaire.Modules.Race;

public sealed record SocialOutcome(SocialOutcomeKind Kind, object? Payload = null)
{
    internal bool Succeeded => Kind is SocialOutcomeKind.Ok or SocialOutcomeKind.NoContent;

    internal static SocialOutcome Ok(object payload) => new(SocialOutcomeKind.Ok, payload);
    internal static SocialOutcome NoContent() => new(SocialOutcomeKind.NoContent);
    internal static SocialOutcome NotFound() => new(SocialOutcomeKind.NotFound);
    internal static SocialOutcome BadRequest(string message) => new(SocialOutcomeKind.BadRequest, message);
    internal static SocialOutcome Conflict(string message) => new(SocialOutcomeKind.Conflict, message);
    internal static SocialOutcome RateLimited() => new(SocialOutcomeKind.RateLimited);
}
