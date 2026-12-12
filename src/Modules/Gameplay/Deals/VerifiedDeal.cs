namespace Joelitaire.Modules.Gameplay;

internal sealed record VerifiedDeal(int DrawCount, BoardSnapshot Board, VerifiedDealAction[] Actions);
internal sealed record VerifiedDealAction(string Action, PileAddress? From, PileAddress? To, int Count = 1);
