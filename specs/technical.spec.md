# Technical guidelines

The stack and architecture below apply across Joelitaire. The first milestone and later mode specifications capture the product decisions made during planning.

- Use .NET for the backend, with ASP.NET Core minimal APIs, source-generated Mediator for CQRS, and FluentValidation in the Mediator pipeline.
- Use React, Redux, and Tailwind CSS for the frontend. React Router matches browser routes from the URL fragment so existing saved game links, Google callbacks, and email confirmation links continue to work. Keep feature routes under the signed-in player area and preserve the shared account layout. Load game and history screens on demand, with a loading status and a reload action for failed route downloads inside the shared layout. Restore focus to the stock control after a keyboard-initiated game action. Protected API requests that receive a session-expired response refresh the account state.
- Use .NET Aspire to run the application and its dependencies locally. See the [local HTTPS spec](local-https.spec.md) for ports and certificates.
- Use ASP.NET Identity with JWT authentication. Google sign-in and linking are available when configured.
- Use SQL Server for persistence and Redis for caching. Use the MIT-licensed core Microsoft.Data.SqlClient driver for SQL Server authentication. Provider-specific Microsoft Entra authentication extensions require a separate dependency and licensing decision when selecting a deployment provider.
- Use Serilog for structured logging and OpenTelemetry for traces, metrics, and logs. Include health probes and security and exception auditing. See [API observability](observability.spec.md) for game metrics and local visualization.
- Publish the API with OpenAPI and serve the Scalar API reference UI.
- Implement shared infrastructure from Joelitaire requirements and the supported framework and library APIs. Use independently authored application code and configuration. Preserve documented behavior and verify with the existing application tests.

## Vertical slices

Group behavior by feature in both projects. API slices own their routes, request and response models, domain rules, and feature data access. Frontend slices under `src/web/src/features/` own their UI components, RTK Query endpoints, and unit tests. Keep host setup, the Redux store, and shared API transport at the application boundary. Share code when multiple slices need the same behavior. The frontend Gameplay feature owns the Klondike board, card interactions, and shared board and action contracts. Single Player and Race own their API responses, game lifecycle, and route-specific behavior. The signed-in app router selects the feature entry point and supplies server mode availability. Each feature handles its own subroutes and availability states. Profile separates personal stats, game history, and rankings. The stats page owns the stats query. Home uses a Single Player entry point for the saved-deal link. Accounts groups sign-in and registration, Google sign-in and linking, and profile settings by use case. Each uses the same session cache. Race lobby route registration composes separate operations for joining, settings, and readiness.

See the [foundation expansion spec](foundations.spec.md) for the approved infrastructure and game mode flags.

## Backend project layout

- `src/Foundations/` contains separate projects for shared SQL Server configuration, JWT security, and web infrastructure.
- `src/Modules/` contains Accounts, Gameplay, Solo, Race, Profile, and Status. Gameplay owns Klondike rules and shared move scoring. Solo and Race own their game lifecycles and persistence and expose public results readers used by Profile. Accounts, Solo, Race, and Eventing own their DbContexts and models. [SQL Server migrations](database-migrations.spec.md) are centralized by context.
- `src/Host/` contains the API, Aspire AppHost, SQL Server migration project, and DbMigrator. The API registers modules and maps routes. Aspire waits for the migrator before starting the API.
- Within backend projects, group files by concern or use case. Keep module registration at the module root, data models with the owning module, and endpoint handlers, validators, and contracts near their feature. Place standalone types in named files. Closely related implementation details may stay together.
- Keep existing EF Core migration IDs and history tables when moving projects so the existing SQL Server data remains usable. Use a stable named Aspire data volume. Existing checkouts can select their prior volume via `Storage:SqlVolume`.

### Backend maintenance

Handwritten C# in Modules and Hosts must compile without unused imports or imports inside namespaces. Enforce these rules through the SDK build, including the required CI suite. Keep historical SQL Server migrations, generated sources, Foundations, and test code outside this lint scope.

Keep operator configuration at the host boundary. Aspire's local web port can be overridden through `LocalWeb:Port` and defaults to 5174. Browser test profiles retain their isolated endpoints. Resolve the browser origin from the same port used for its endpoint. Share protocol timing values within their owning multiplayer module, with the reconnect forfeit deadline derived from the disconnect threshold and grace period.

Keep friendship and invitation writes on the same per-relationship transaction boundary. An accepted invitation and its room must commit together. Keep race notifications downstream of the committed transition and inside the ordered room queue. Receipt replays do not emit another update. Hosted polling and game deadlines use the injected TimeProvider.

Reject malformed AppHost browser-test and preview flags before composing resources. Validate SMTP host, port, and sender at API startup. Omitted values retain their existing defaults. Startup errors identify the invalid configuration key.

### Configuration sources

AppHost and API load checked-in defaults and environment-specific JSON, then the optional ignored `appsettings.Local.json`. User secrets, environment variables, and command-line settings retain higher priority. DbMigrator uses its own local file and gets the shared base defaults without copying the API local file. Local overrides are excluded from publish output. The setup script creates complete local defaults for a new checkout and preserves files already present.

AppHost JSON owns local resource settings, including the web and observability ports, container image tags, the SQL volume, and preview flags. Aspire constructs resource references, generated connection strings, and browser-test overrides. Modules read their operator settings from the API configuration. Verify precedence with conflicting JSON and environment settings and verify that default Aspire resource endpoints still match the local profile.

## Server authority

The server owns the deal, game state, move legality, turn progression, and recorded results. Clients submit actions and render the state the server returns. Withhold the identities of face-down cards and the unrevealed stock order from clients. Reuse the same server-side Klondike rules for solo and multiplayer. Every current and future networked game mode must accept a client-generated command ID and an expected board version for gameplay actions. Scope command IDs to the game and authenticated player. Persist an accepted action and its response atomically. Repeating the same command returns its original result without applying it again. Reject ID reuse with a different payload, and enforce the expected board version for new commands. Before release, verify a retry after a lost acknowledgment and reconnection.

## Frontend design system

Use shared shadcn-style primitives and Tailwind v4 for application buttons, navigation actions, text and number inputs, native selects, panels, and history tables. Keep semantic tokens in the existing CSS entry point and use Joelitaire's palette for all modes. Shared components preserve native form semantics, accessible labels, keyboard focus, and disabled states. Keep the Klondike board and its pointer interactions in the gameplay feature. Verify account entry, new-game setup, lobby settings, game actions, and history through the existing UI tests.

Apply the palette and typography in [DESIGN.md](../DESIGN.md). Use distinct amber focus and selection indicators, stable pending feedback, and visible text for recoverable and blocking errors.
