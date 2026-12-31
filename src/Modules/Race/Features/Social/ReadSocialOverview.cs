using Mediator;

namespace Joelitaire.Modules.Race;

public sealed record ReadSocialOverview(string Owner) : IQuery<SocialView>;
