using Joelitaire.Modules.Gameplay;

namespace Joelitaire.Modules.Race;

internal sealed record RaceRunSnapshot(BoardSnapshot Board, long? Score, int Version, DateTimeOffset? EndedAt,
    string Status, RaceUndoSnapshot[] Undo);
