# API conventions

## Endpoints and operation ownership

Keep HTTP binding and response mapping at the endpoint. Register the endpoint through the owning IWebModule and pass the cancellation token through dispatch, handlers, and data access. Follow [API and account boundaries](api-security.md) for authorization, ownership, feature flags, and game-state projection.

Keep operation-specific requests, responses, handlers, and validators with the owning feature. Expose contracts across module boundaries when another module has a concrete need for them. Follow the module's existing route, versioning, and error conventions.

## Commands and queries

- Queries read business state and return a projection. Keep gameplay changes and domain events in commands.
- Commands validate the operation and apply business changes through the owning module. For writes with a durable integration event, use the existing outbox pattern and save the business change and outbox record atomically.
- Use a public sealed Mediator command or query handler with ValueTask and cancellation. Add a FluentValidation validator for every command and paginated query and run it through the shared Mediator pipeline. Keep ownership, current game state, and concurrency checks in the operation that reads or mutates that state.
- Follow the [Mediator reference](../skills/mediator-reference/SKILL.md) for dispatched operations and [query patterns](../skills/query-patterns/SKILL.md) for EF Core reads.
