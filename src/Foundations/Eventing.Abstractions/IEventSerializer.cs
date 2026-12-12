namespace Joelitaire.Foundations.Eventing.Abstractions;

public interface IEventSerializer
{
    (string Type, string Payload) Serialize(IIntegrationEvent message);
    IIntegrationEvent Deserialize(string type, string payload);
}
