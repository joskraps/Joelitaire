using Joelitaire.Modules.Gameplay;

namespace Joelitaire.Modules.Race;

public sealed record BotAction(string Action, PileAddress? From = null, PileAddress? To = null, int Count = 1);
