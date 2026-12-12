using Joelitaire.Modules.Gameplay;

namespace Joelitaire.Modules.Solo;

internal sealed record SoloState(BoardSnapshot Board, BoardSnapshot[] History, long?[]? ScoreHistory = null, long? RawScore = null);
