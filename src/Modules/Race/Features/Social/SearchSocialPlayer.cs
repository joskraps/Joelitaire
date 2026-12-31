using Mediator;

namespace Joelitaire.Modules.Race;

public sealed record SearchSocialPlayer(string Owner, string? Username) : IQuery<SocialOutcome>;
