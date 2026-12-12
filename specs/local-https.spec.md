# Local HTTPS

Aspire starts the API over HTTPS and Vite over HTTPS on port 5174. A development-only YARP listener inside Joelitaire.AppHost listens on loopback port 443 for `https://joelitaire.localhost` and forwards frontend traffic, API calls, and WebSocket upgrades to Vite. Vite uses the API's HTTPS endpoint for same-origin `/api` calls. Aspire waits for the SQL Server DbMigrator to complete before starting the API. [Database migrations spec](database-migrations.spec.md)

Set up a trusted current-user development certificate with SANs for the requested hostname and loopback. Keep the certificate and key outside the repository. Validate TLS on proxy hops. Vite fails clearly if port 5174 is occupied. On Windows, a hostname-specific HTTP.sys binding lets the proxy share IIS port 443. On a machine with a free port 443, the proxy uses a Kestrel loopback listener. The direct Vite URL is `https://localhost:5174`.

Verify both web URLs, direct API health, and authenticated API requests through the named proxy. Check that a WebSocket can connect through the named proxy.

## Google sign-in locally

Register a Google Web application OAuth client with the exact development redirect URI `https://localhost:5174/api/account/google/callback`. Set `Authentication:Google:Enabled` to `true`, configure `Authentication:Google:Origin` as `https://localhost:5174` and store `Authentication:Google:ClientId` and `Authentication:Google:ClientSecret` in the API project user secrets. Sign-in and registration route Google sign-in to the registered origin. For linking an existing account, open that origin directly and sign in there before visiting Profile. Restart Aspire after updating API secrets. Production needs its own registered HTTPS origin and exact callback. Keep the ClientSecret out of source control and the frontend.

## Email confirmation locally

To enable the confirmation gate in the local Aspire app, set `Accounts__EmailConfirmation__Origin=https://joelitaire.localhost` in the AppHost shell before starting the app. Aspire passes the confirmation origin to the API and sends local email to Mailpit. Open the mail resource inbox from the Aspire dashboard to inspect the message. For a deployment, configure the API confirmation origin and a working SMTP sender before enabling the gate. A confirmation origin is required to enforce verification.
