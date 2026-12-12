using System.Text.Json.Serialization;

namespace Joelitaire.Modules.Solo;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record CreateGameOptions(int? DrawCount, int? TimerMinutes);
