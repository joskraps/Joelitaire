namespace Joelitaire.Foundations.Eventing.Abstractions;

public interface IOutboxWriter
{
    void Stage(object transactionContext, IIntegrationEvent message);
}
