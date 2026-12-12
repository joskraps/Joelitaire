using Joelitaire.Modules.Gameplay;

namespace Joelitaire.Modules.Race;

internal sealed record BotMatchCard(string Suit, int Rank)
{
    public static BotMatchCard From(Card card) => new(card.Suit.ToString().ToLowerInvariant(), card.Rank);
}
