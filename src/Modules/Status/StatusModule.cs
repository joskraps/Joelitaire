using Mediator;
using Joelitaire.Foundations.Web;

namespace Joelitaire.Modules.Status;

public sealed class StatusModule : IWebModule
{
    public void Add(WebApplicationBuilder builder) { }

    public void Map(WebApplication app) =>
        app.MapGet("/api/status", (IMediator mediator, CancellationToken cancellation) =>
            mediator.Send(new GetStatusQuery(), cancellation));
}
