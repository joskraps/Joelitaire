# Architecture

Use the [technical spec](../../specs/technical.spec.md) for the current layout. Modules own their vertical slices, including endpoints, domain state and module data. Foundations owns reusable infrastructure. The API and Aspire AppHost compose the modules and local services.

Register web modules through the API's IWebModule composition. Use source-generated Mediator and FluentValidation for new command and query slices. Keep the API as the composition root. Register each CQRS module assembly in the scoped Mediator configuration and discover validators from registered module assemblies. Prefer an existing module unless the feature has its own cohesive domain and persistence boundary.

Gameplay owns shared Klondike rules and card scoring. Race and Solo own their respective timers, outcomes and persistence. Put browser routes and shared providers in app, and components, endpoint definitions and UI tests under the owning feature in src/web/src/features.
