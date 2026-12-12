using System.Text.Json;
using Joelitaire.Foundations.Eventing.Abstractions;

namespace Joelitaire.Foundations.Eventing;

internal sealed class JsonEventSerializer(IEnumerable<EventType> registered) : IEventSerializer
{
    private readonly Dictionary<string, Type> byName = registered.ToDictionary(entry => entry.Name, entry => entry.Type);
    private readonly Dictionary<Type, string> byType = registered.ToDictionary(entry => entry.Type, entry => entry.Name);

    public (string Type, string Payload) Serialize(IIntegrationEvent message) =>
        (byType[message.GetType()], JsonSerializer.Serialize(message, message.GetType()));

    public IIntegrationEvent Deserialize(string type, string payload) =>
        (IIntegrationEvent)(JsonSerializer.Deserialize(payload, byName[type])
            ?? throw new InvalidOperationException("Event payload was empty."));
}
