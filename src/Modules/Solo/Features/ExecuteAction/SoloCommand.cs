using System.Text.Json.Serialization;
using Joelitaire.Modules.Gameplay;

namespace Joelitaire.Modules.Solo;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record SoloCommand(
    [property: JsonRequired] Guid CommandId,
    string Action,
    [property: JsonRequired] int ExpectedVersion,
    PileAddress? From,
    PileAddress? To,
    int? Count);
