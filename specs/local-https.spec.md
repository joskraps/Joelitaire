# Local HTTPS

Aspire starts the API over HTTPS and exposes Vite directly at https://localhost:5174 by default. Set `LocalWeb:Port` in AppHost local JSON or override it per run with `LocalWeb__Port` in the AppHost shell. Update any registered local OAuth callback and explicit email origin to match a custom port. Vite forwards same-origin /api requests to the API's HTTPS endpoint. The isolated e2e profile exposes Vite at https://localhost:5175. Aspire waits for the SQL Server DbMigrator to complete before starting the API. [Database migrations spec](database-migrations.spec.md)

Set up a trusted current-user development certificate with SANs for localhost and loopback. Keep the certificate and key outside the repository. Vite validates TLS to the API and fails clearly if its configured port is occupied. AppHost does not bind port 443.

Verify Vite HTTPS, direct API health, and authenticated requests and realtime updates through the Vite URL.

## Google sign-in locally

Register a Google Web application OAuth client with the exact development redirect URI `https://localhost:5174/api/account/google/callback`. Set `Authentication:Google:Enabled` to `true`, configure `Authentication:Google:Origin` as `https://localhost:5174` and store `Authentication:Google:ClientId` and `Authentication:Google:ClientSecret` in the API project user secrets. Sign-in and registration route Google sign-in to the registered origin. For linking an existing account, open that origin directly and sign in there before visiting Profile. Restart Aspire after updating API secrets. Production needs its own registered HTTPS origin and exact callback. Keep the ClientSecret out of source control and the frontend.

## Email confirmation locally

To enable the confirmation gate in the local Aspire app, set `Accounts__EmailConfirmation__Origin=https://localhost:5174` in the AppHost shell before starting the app. Aspire passes the confirmation origin to the API and sends local email to Mailpit. Open the mail resource inbox from the Aspire dashboard to inspect the message. For a deployment, configure the API confirmation origin and a working SMTP sender before enabling the gate. A confirmation origin is required to enforce verification.
