using Joelitaire.Modules.Gameplay;

namespace Joelitaire.Modules.Race;

internal sealed record RaceUndoSnapshot(BoardSnapshot Board, long Score);
