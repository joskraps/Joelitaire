using Mediator;

namespace Joelitaire.Modules.Accounts;

public sealed record ReadSupporterPack(string PlayerId) : IQuery<bool>
{
    internal const string ClaimType = "joelitaire:supporter_pack";
    internal const string ClaimValue = "illustrated_decks";
}
