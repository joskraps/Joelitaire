using System.Text.Json.Serialization;
using Joelitaire.Modules.Gameplay;

namespace Joelitaire.Modules.Race;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record CoopCommand([property: JsonRequired] Guid CommandId, [property: JsonRequired] int ExpectedVersion,
    string Action, PileAddress? From, PileAddress? To, int? Count);
