---
name: add-feature
description: Add a .NET vertical slice or API operation to an existing Joelitaire module.
---

# Add a backend feature

1. Read the owning spec. For behavior changes, record the acceptance cases before implementation.
2. Locate the owning module and operation under its Features folder. Read the [architecture rules](../../rules/architecture.md) and [API conventions](../../rules/api-conventions.md).
3. Keep the endpoint, operation-specific contracts, validation, and handler together. Use the module's public contracts for genuine consumers across module boundaries. Reuse Gameplay for Klondike behavior.
4. Wire the operation through the owning IWebModule. Send commands and queries through IMediator and follow the [Mediator reference](../mediator-reference/SKILL.md). For EF Core reads, use [query patterns](../query-patterns/SKILL.md).
5. Verify the acceptance scenarios through the route or operation entry point. Follow the [testing guide](../testing-guide/SKILL.md) and [architecture guard](../../workflows/architecture-guard.md).
