# Application scaffold

Aspire starts the ASP.NET Core API and Vite frontend and provides SQL Server and Redis connection configuration to the API. The frontend uses a same-origin development proxy for API requests. The API retains `GET /api/status` for smoke checks. The browser opens the [account screen](accounts.spec.md) for signed-out players and [Home](player-home.spec.md) by default after sign-in. The API exposes health endpoints and publishes OpenAPI and Scalar in development.

Verify that the solution and frontend build, the frontend reaches the API, and Aspire starts SQL Server and Redis when a container engine is available. See the [first playable spec](first-playable.spec.md) for current game behavior and planned co-op acceptance.
