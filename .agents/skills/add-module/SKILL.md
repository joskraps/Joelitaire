---
name: add-module
description: Add a Joelitaire backend module with its own vertical slices, registration and optional SQL Server persistence.
---

# Add a module

Use the [architecture rules](../../rules/architecture.md) to confirm the boundary. Match the shape of a nearby module such as Race for persistent features or Status for a small endpoint slice. Keep standalone types with the owning feature.

For a web module, implement IWebModule, reference its project from Joelitaire.Api, register it with AddJoelitaireModules in the API Program.cs, and add the project under Modules in Joelitaire.slnx. When the module owns data, register its DbContext through AddJoelitaireSql with a module-specific migration history table, wire the matching local migration hook, and follow [create-migration](../create-migration/SKILL.md). Verify a mapped endpoint or other normal entry point after building the solution.

For modules using CQRS, add the module assembly marker to the API host's AddMediator registration. The IWebModule composition discovers validators. See the [Mediator reference](../mediator-reference/SKILL.md).
