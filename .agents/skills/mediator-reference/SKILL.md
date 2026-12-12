---
name: mediator-reference
description: Implement and review Joelitaire CQRS commands, queries, handlers, and FluentValidation.
---

# Mediator reference

- Use source-generated Mediator. Reference Mediator.Abstractions in libraries through the shared Web foundation and keep Mediator.SourceGenerator in the API host.
- Implement ICommand<TResponse> for writes and IQuery<TResponse> for reads. Keep contracts near their use case and use public sealed ICommandHandler or IQueryHandler implementations with ValueTask<TResponse> Handle. Forward cancellation through IMediator.Send and EF Core. Use ConfigureAwait(false) on handler awaits.
- Give each command and paginated query an AbstractValidator<T> in the same feature. Module composition discovers public validators by assembly. The shared ValidationBehavior invokes them before the handler and maps invalid input to HTTP 400 through the endpoint or shared exception handling. Keep state-dependent rules in the handler or domain.
- For a new CQRS module, register IWebModule and add its assembly marker to AddMediator in the API host. If contracts move to a separate assembly, list both markers.
- Use Single Player CreateGame and Profile SoloHistory as the command and paginated query examples. Follow the [API conventions](../../rules/api-conventions.md).
