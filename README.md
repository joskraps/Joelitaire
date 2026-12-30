# Joelitaire

Joelitaire is a Klondike Solitaire game with Single Player, configurable scoring and timers, saved deals, game history, and rotating [Solo Challenges](specs/solo-challenges.spec.md). Optional previews add [private co-op](specs/private-coop.spec.md), [shared-board competition](specs/shared-board-competition.spec.md), Bot and Player Exhibition, [Daily and Weekly Solo ladders](specs/single-player-ladder.spec.md), and Ranked Race. Daily Solo offers three ranked attempts on the same deal, with decreasing completion score percentages and unranked practice once ranked play is finished. Open **Your stats** from the account dropdown to see your results and ranked solo scores and ranks. The account dropdown opens [Friends](specs/friends.spec.md) for friend requests, online status and direct multiplayer invitations. It also opens **Achievements**, where players can see private [badges and placement awards](specs/achievements.spec.md) for Solo and race modes. A compact preview of earned badges and medals appears on the left of the bottom status bar. Profile, Friends, Achievements, Your stats, and Game history also share account page navigation. The server owns each board, validates moves, and records results. The [game specs](specs/) describe the rules and release status.

Gameplay clocks start on the first legal card move or stock action. In [two-player races](specs/multiplayer-modes.spec.md#player-exhibition-rules), either player can start the shared clock.

The signed-in Home dashboard includes personal scores and ranks for the current UTC period and all time in Daily and Weekly Solo. [Home spec](specs/player-home.spec.md)

Home puts a saved deal first and groups additional games by how you play. Private room hosts can share an invite link, and completed games link directly to their history view. [Player journeys](specs/player-journeys.spec.md)

Weekly Solo gives entrants the same five verified deals in attempt order. Starting a ranked solo run reveals the board and starts its timer. In Ranked Race, the shared timer starts when the board is revealed after both game screens have loaded. [Solo ladder rules](specs/single-player-ladder.spec.md) · [Ranked Race rules](specs/ranked-race.spec.md)

Open **Profile → Appearance** to choose Classic or preview the thirty illustrated decks. The [supporter pack](specs/deck-themes.spec.md) unlocks the illustrated decks for the account. The browser remembers the deck selection. During deployment, the Accounts migration grants the pack to the existing `joskraps2` account. It skips the grant if that account does not exist yet.

Use the sun switch in the header to turn [Light mode](specs/web-app.spec.md#light-and-dark-appearance) on or off. The browser remembers the setting separately from the deck theme.

Provision the private artwork bundle before enabling a supporter deployment. Each deck supplies a `<deck-id>-back.png` and a `<deck-id>-faces.webp` sprite sheet. Locally, put both files in `src/Host/Joelitaire.Api/deck-artwork/`. For Docker, bind-mount the directory read-only at `/app/deck-artwork`. In Helm, set `api.deckArtworkClaim` to an existing PVC populated with the files. The API mounts it read-only at the same path. The API uses `deck-artwork` under its content root by default. Set `DeckArtwork__Directory` to override the path for a custom deployment. Keep the artwork outside the web root and public repositories. To prepare new themes, use the [card artwork creation rule](specs/deck-themes.spec.md#card-artwork-creation) and the browser-test Chromium installation.

## Technology stack

| Area | Technologies |
|---|---|
| Web | React 19, React Router, TypeScript, Vite 8, Redux Toolkit and RTK Query, Tailwind CSS 4, shadcn-style components built with Radix UI |
| API | .NET 10 and ASP.NET Core Minimal APIs, source-generated Mediator for CQRS, FluentValidation, OpenAPI and Scalar |
| Accounts | ASP.NET Core Identity, JWT sessions, optional Google, Amazon and Apple sign-in, SMTP email confirmation |
| Data and jobs | EF Core with SQL Server, Redis and HybridCache, a SQL-backed event outbox, and Hangfire |
| Realtime | Server-sent events for live races, with an authenticated SignalR endpoint also available in the API |
| Local development | .NET Aspire, Docker, and Mailpit |
| Observability | Serilog and OpenTelemetry, with local Aspire, Prometheus, and Grafana dashboards |
| Tests | xUnit with SQL Server integration tests, Vitest with jsdom, React Testing Library, MSW, and Playwright with Gherkin |

The repository uses spec-driven development and vertical slices. Backend features live under `src/Modules`, shared infrastructure under `src/Foundations`, and the API, Aspire, migrations, and DbMigrator projects under `src/Host`. Frontend features live under `src/web/src/features`. [Technical spec](specs/technical.spec.md)

Joelitaire-owned source code and assets are [all rights reserved](LICENSE). See [third-party notices and asset provenance](THIRD-PARTY-NOTICES.md) for dependency and asset licenses. The production release is intended for a hosted Azure service using private server images and framework-dependent Linux binaries.

## Run locally

Use Windows, PowerShell 7, the .NET 10 SDK selected by [global.json](global.json), Node.js 24 with npm, and a running Docker engine with Linux containers. Run these commands from the repository root.

```powershell
pwsh -File scripts/setup-local-https.ps1
dotnet run --project src/Host/Joelitaire.AppHost
```

Run the certificate setup on first use or when the certificate needs renewal. Aspire provisions local services and runs DbMigrator after SQL Server is ready. After DbMigrator applies the Accounts, Eventing, Solo, and Race migrations and prepares Hangfire, Aspire starts the API and Vite. Open the web app and register or sign in.

### Stop or restart Aspire

Press `Ctrl+C` in the terminal running the AppHost. To stop Joelitaire from another PowerShell terminal, run this from the repository root.

```powershell
aspire stop --apphost ./src/Host/Joelitaire.AppHost/Joelitaire.AppHost.csproj
```

This preserves the SQL Server data volume. To restart Aspire, stop it and rerun `dotnet run --project src/Host/Joelitaire.AppHost`.

### Local service URLs

| Service | Local URL |
|---|---|
| Joelitaire | [Public homepage](https://localhost:5174), [game and sign-in](https://localhost:5174/play/), [how to play](https://localhost:5174/how-to-play/) |
| API health | [https://localhost:5080/health](https://localhost:5080/health), [liveness probe](https://localhost:5080/alive) |
| API reference | [Scalar](https://localhost:5080/scalar/v1), [OpenAPI JSON](https://localhost:5080/openapi/v1.json) |
| Hangfire | [Local jobs dashboard](https://localhost:5080/jobs) |
| Aspire | [http://localhost:15800](http://localhost:15800). Use the tokenized login URL printed on startup. |
| Grafana | [Joelitaire API dashboard](http://localhost:13000/d/joelitaire-api/joelitaire-api) |
| Prometheus | [http://localhost:19090](http://localhost:19090) |
| Mailpit | Open the `mail` resource’s **inbox** endpoint in Aspire. Aspire assigns the port. |

Keep the local service ports free. Aspire persists SQL data in the `joelitaire-sql-data` volume. Set `Storage:SqlVolume` on the AppHost to reuse a previous volume. [Local HTTPS spec](specs/local-https.spec.md)

## Configuration

Run `pwsh -File scripts/setup-local-configuration.ps1` to seed ignored `appsettings.Local.json` files for AppHost, API, and DbMigrator. The script preserves existing files. Each file starts with the project's configurable nonsecret defaults, including API development overrides. The checked-in [AppHost defaults](src/Host/Joelitaire.AppHost/appsettings.json) and [API defaults](src/Host/Joelitaire.Api/appsettings.json) also work without local files. DbMigrator shares the API's checked-in migration default and has its own local overrides.

| Source | What belongs there |
| --- | --- |
| `appsettings.json` and `appsettings.Development.json` | Shared defaults. Use AppHost JSON for the local web port, SQL volume, preview flags, Mailpit image, and observability ports and images. Use API JSON for feature settings, SMTP defaults, support contact, deck artwork directory, logging, and cache. |
| Ignored `appsettings.Local.json` | Personal overrides for the owning project. For example, set AppHost's `LocalWeb.Port` or the API's `DeckArtwork.Directory`. Remove a key to inherit future changes to its checked-in default. |
| User secrets or deployment secret environment variables | Signing key, SQL or Redis connection strings containing credentials, OAuth credentials, Apple private key, and SMTP credentials. |
| Environment variables | Per-run and deployment overrides, such as `LocalWeb__Port`, `BrowserTests__Enabled`, and production origins or SMTP endpoints. Environment variables use `__` in place of `:`. |
| Aspire-generated environment variables | Connection strings for managed SQL and Redis, Mailpit host and port, TLS file paths, frontend API proxy target, and isolated browser-test settings. Set their inputs on AppHost when available. Aspire passes the resolved values to each child process. |

For application settings, later sources take precedence in this order: base JSON, environment-specific JSON, local JSON, user secrets in Development, environment variables, then command-line settings where supported. DbMigrator reserves its command line for migration commands. Local JSON is excluded from published output.

| Setting | Where to set it | Purpose |
|---|---|---|
| `GameModes:PrivateCoop`, `GameModes:SharedBoardCompetition`, `GameModes:DailySolo`, `GameModes:WeeklySolo`, `GameModes:RankedRace`, `GameModes:SameDealRace` | AppHost for local Aspire, API for a standalone deployment | These previews default to off. Same-Deal Race enables both Exhibition modes locally. A standalone API also needs `RaceLobbyPreview=true` to release the Exhibition routes. |
| `GameModes:Solo` | API | Regular Single Player is enabled by default. The API checks availability on game routes. |
| `Storage:SqlVolume` | AppHost | Select the Docker volume for SQL Server. |
| `LocalWeb:Port` | AppHost | Override the ordinary local web HTTPS port. Defaults to `5174`. The isolated browser test profile uses `5175`. Browser test and preview flags accept `true` or `false`. |
| `LocalMail:Image`, `LocalMail:Tag` | AppHost | Set the Mailpit image and tag. Defaults to `axllent/mailpit:v1.27.8`. |
| `LocalMetrics:Prometheus:Image`, `LocalMetrics:Prometheus:Tag`, `LocalMetrics:Prometheus:Port` | AppHost | Set the local Prometheus image and host port. Defaults to `prom/prometheus:v3.5.1` on `19090`. |
| `LocalMetrics:Grafana:Image`, `LocalMetrics:Grafana:Tag`, `LocalMetrics:Grafana:Port` | AppHost | Set the local Grafana image and host port. Defaults to `grafana/grafana:12.3.1` on `13000`. |
| `BrowserTests:Enabled`, `BrowserTests:PasswordRecovery` | AppHost | Both default to `false`. The test runner supplies these as environment variables to select the isolated profile. |
| `ConnectionStrings:joelitaire`, `ConnectionStrings:cache` | API | SQL Server and Redis connections. Aspire supplies both locally. |
| `ConnectionStrings:joelitaire` | DbMigrator | SQL Server connection with schema-change permissions. Aspire supplies it locally. |
| `DatabaseOptions:MigrationsAssembly` | AppHost for a shared local override, API and DbMigrator for standalone deployments | Shared migration assembly, defaulting to `Joelitaire.Migrations.SqlServer`. |
| `Cache` | API | Key prefix, TLS, expiry and local expiry, and key and payload limits. |
| `Auth:SigningKey` | API secret | Base64-encoded key of at least 32 bytes. Production requires a stable key. Set one locally to keep existing sign-ins valid through API restarts. |
| `AbuseProtection:RegistrationPermitLimit` | API | New-account attempts per ten minutes per trusted client IPv4 address or IPv6 /64, defaults to `5`. The isolated e2e profile uses `100`. [Abuse protection](specs/abuse-protection.spec.md) |
| `Authentication:Google:Enabled`, `Origin`, `ClientId`, `ClientSecret` | API | Google sign-in and account linking. The flag defaults to `true` and Google requires credentials and the exact HTTPS frontend origin. |
| `Authentication:Amazon:Enabled`, `Origin`, `ClientId`, `ClientSecret` | API | Login with Amazon and explicit account linking. Defaults to `false`, requires credentials and the exact HTTPS frontend origin. |
| `Authentication:Apple:Enabled`, `Origin`, `ClientId`, `TeamId`, `KeyId`, `PrivateKey` | API | Sign in with Apple and explicit account linking. Defaults to `false`. Uses the Services ID and server-side ES256 signing key. |
| `Accounts:EmailConfirmation:Origin` | AppHost for local Aspire, API for a standalone deployment | Opt in to email confirmation and password recovery using the public HTTPS frontend origin. |
| `Support:Email`, `Support:OperatorName` | API | Public support mailbox and production service operator. Configure and verify both before opening registration. [Support and retention policy](specs/account-support.spec.md) |
| `Mail` | API | SMTP host, port, sender, username, password, and STARTTLS. Aspire supplies its Mailpit host and port and disables STARTTLS locally. |
| `Web:AllowedOrigins`, `Web:TrustedProxies`, `Web:Cultures` | API | Allowed frontend origins, trusted reverse proxies, and supported cultures. The default culture is `en-US`. |
| `Serilog`, `OpenTelemetryOptions` | API | Log levels and sinks, telemetry enablement, metrics and tracing, meter names, and OTLP exporters. |

To enable a preview across local restarts, edit the flag in the ignored **AppHost** `appsettings.Local.json` or save it in the AppHost user-secrets store and restart Aspire. Set it to `false` to disable it again.

```powershell
dotnet user-secrets set 'GameModes:DailySolo' 'true' --project src/Host/Joelitaire.AppHost
```

For a single run, set the environment variable in the same PowerShell session before starting Aspire. This example enables the Exhibition modes.

```powershell
$env:GameModes__SameDealRace = 'true'
dotnet run --project src/Host/Joelitaire.AppHost
```

### External sign-in providers

Configure external sign-in on the **API**. Put `Enabled` and the exact public HTTPS `Origin` under `Authentication:<Provider>` in the API's ignored `appsettings.Local.json`. For local Google sign-in, set `Origin` inside the `Google` object under `Authentication` to `https://localhost:5174`. Deployment environment variables include `Authentication__Google__Origin` and `Authentication__Google__Enabled`. Store credentials in API user secrets locally and your deployment secret store elsewhere. Restart the API after changes. Disabling a provider preserves existing account links and sessions. Accounts with a local password can still sign in.

The API's [appsettings.json](src/Host/Joelitaire.Api/appsettings.json) lists the upstream OAuth URLs. Local JSON can override them, and environment variables take precedence. For example, `Authentication__Amazon__TokenInfoEndpoint` overrides Amazon's token-info URL.

| Provider | URL keys under `Authentication:<Provider>` |
| --- | --- |
| Google | `AuthorizationEndpoint`, `TokenEndpoint`, `UserInformationEndpoint` |
| Amazon | `AuthorizationEndpoint`, `TokenEndpoint`, `UserInformationEndpoint`, `TokenInfoEndpoint` |
| Apple | `AuthorizationEndpoint`, `TokenEndpoint`, `KeysEndpoint`, `RevocationEndpoint` |

Each override must use HTTPS on the host shown in the default URL, with the default port and no credentials, query, or fragment. These URLs point to the provider. Register Joelitaire's exact HTTPS callback URL separately using the paths below. Provider IDs, callback paths, OAuth scopes, and token validation rules are application contracts.

#### Google

1. In Google Cloud, configure your consent screen under **Google Auth Platform**. Add your Google account as a test user if your app is in testing mode. Under **Clients**, create a **Web application** OAuth client.
2. Add `https://localhost:5174/api/account/google/callback` as an authorized redirect URI. For staging or production, register that environment's exact HTTPS origin with the same callback path. [Google OAuth setup](https://developers.google.com/identity/protocols/oauth2/web-server)
3. Set Google's `Origin` and `Enabled` in API local JSON. From the repository root, save the credentials on the API project.

```powershell
dotnet user-secrets set 'Authentication:Google:ClientId' '<client-id>' --project src/Host/Joelitaire.Api
dotnet user-secrets set 'Authentication:Google:ClientSecret' '<client-secret>' --project src/Host/Joelitaire.Api
```

Restart Aspire and open `https://localhost:5174`. Verify **Continue with Google** on Sign In and Registration. For an existing account, sign in at that same origin and link Google through Profile. To disable Google, set `Authentication:Google:Enabled` to `false` and restart. Existing deployments that omit the flag continue to use Google when configured. [Google setup in the local HTTPS spec](specs/local-https.spec.md#google-sign-in-locally)

#### Amazon

1. Create a [Login with Amazon Security Profile](https://developer.amazon.com/docs/login-with-amazon/register-web.html) in the Amazon Developer Console with Joelitaire's privacy notice URL. Register the exact HTTPS callback `/api/account/amazon/callback` in its allowed return URLs. For local testing, register the HTTPS origin you will use if the provider allows it.
2. Set Amazon's `Origin` and `Enabled` in API local JSON, then save the API-only client ID and client secret and restart the API.

```powershell
dotnet user-secrets set 'Authentication:Amazon:ClientId' '<client-id>' --project src/Host/Joelitaire.Api
dotnet user-secrets set 'Authentication:Amazon:ClientSecret' '<client-secret>' --project src/Host/Joelitaire.Api
```

Choose **Continue with Amazon** to sign in or create an account. Existing players open Profile, sign in recently if necessary, and select **Link Amazon account**. Google, Amazon and Apple can all be linked to the same Joelitaire account, even when the providers have different email addresses. Link status appears in Profile. The Joelitaire email is independent of provider emails and cannot be changed once assigned. Amazon supplies only the provider account identifier. Set and confirm your email in Profile if required. For Docker and Helm, supply `Authentication__Amazon__Enabled`, `Authentication__Amazon__Origin`, `Authentication__Amazon__ClientId` and `Authentication__Amazon__ClientSecret` through the API environment and secret configuration. In Helm place the flag, origin and client ID in `api.env`, and add `Authentication__Amazon__ClientSecret` to both `api.secretKeys` and the Secret referenced by `api.runtimeSecret`. Disable Amazon by setting its flag to `false`. Live credential and release verification remains deferred until the production provider is selected. See [Login with Amazon](specs/accounts.spec.md#login-with-amazon).

#### Apple

1. Confirm eligibility for web sign-in in [Apple Developer](https://developer.apple.com/help/account/capabilities/configure-sign-in-with-apple-for-the-web). Enable Sign in with Apple on the primary App ID, create a Services ID associated with that App ID, and register the production domain and exact HTTPS return URL `https://<your-domain>/api/account/apple/callback`. Apple requires a registered domain; localhost and IP-address callbacks are unsupported.
2. Create a Sign in with Apple key, download the `.p8` key securely, and record the Team ID, Key ID and Services ID. Keep the private key on the API server and outside source control. The API generates short-lived ES256 client secrets for token exchange and revocation, so no static client secret needs rotation.
3. Set Apple's registered `Origin` and `Enabled` in API local JSON. Save the credentials in API user secrets locally or use your production secret store. The following PowerShell example reads the downloaded key from a local file. Replace each placeholder with the values from Apple Developer.

```powershell
dotnet user-secrets set 'Authentication:Apple:ClientId' '<services-id>' --project src/Host/Joelitaire.Api
dotnet user-secrets set 'Authentication:Apple:TeamId' '<team-id>' --project src/Host/Joelitaire.Api
dotnet user-secrets set 'Authentication:Apple:KeyId' '<key-id>' --project src/Host/Joelitaire.Api
dotnet user-secrets set 'Authentication:Apple:PrivateKey' (Get-Content -Raw '<path-to-AuthKey.p8>') --project src/Host/Joelitaire.Api
```

For Docker and Helm, supply `Authentication__Apple__Enabled`, `Authentication__Apple__Origin`, `Authentication__Apple__ClientId`, `Authentication__Apple__TeamId`, `Authentication__Apple__KeyId` and `Authentication__Apple__PrivateKey` to the API using the existing environment and secret configuration. In Helm place the non-secret settings in `api.env` and add `Authentication__Apple__PrivateKey` to both `api.secretKeys` and the Secret referenced by `api.runtimeSecret`. Keep the key and persistent ASP.NET Data Protection key storage available for revocation of linked Apple authorizations. The API accepts PEM with literal newlines or escaped `\n` sequences. Keep the flag off until the registered origin and real credential flow have been verified.

Choose **Continue with Apple** to sign in or register. Existing players can sign in, open Profile, and choose **Link Apple account** alongside Google and Amazon. Apple supplies a provider identity and a protected refresh token for revocation on deletion. Assign and confirm a separate Joelitaire email in Profile when required. If players choose to use an Apple private relay address for Joelitaire email, register your outbound email sources with Apple before release. See [Sign in with Apple](specs/accounts.spec.md#sign-in-with-apple).

### Email confirmation locally

Set the confirmation origin in the AppHost shell and restart Aspire.

```powershell
$env:Accounts__EmailConfirmation__Origin = 'https://localhost:5174'
dotnet run --project src/Host/Joelitaire.AppHost
```

Register with a test email or assign the first email in Profile. The assigned email is read-only. Open the confirmation message in Mailpit and follow the link. Players can sign in and use Profile to finish confirmation before playing. Sign out after verifying the email, select Forgot password and enter the username. Open the reset email in Mailpit, choose a new password within 24 hours, and sign in again. The reset invalidates prior sessions for that account. Use `Remove-Item Env:Accounts__EmailConfirmation__Origin -ErrorAction SilentlyContinue` in the launch shell and restart to remove this session's override.

### Account deletion

Open Profile from the account menu and choose Delete account. Confirm by typing DELETE and entering your current password. An account without a local password requires a recent sign-in with a linked provider. Successful deletion removes the account and private game data, signs out all existing sessions, and preserves completed shared results anonymously for other players. See the [account deletion spec](specs/accounts.spec.md#account-deletion).

### Local metrics and logs

Use Aspire for resource console output, structured API logs, traces, and metrics. Prometheus receives API metrics directly over OTLP and Grafana provisions the Joelitaire API dashboard. The local Grafana instance starts with `admin` as both the username and password. Play a game or join a ranked queue to populate the gameplay panels. [API observability spec](specs/observability.spec.md)

A standalone API can export to an external backend with `OpenTelemetryOptions:Exporter:Otlp:Enabled`, `Endpoint`, and `Protocol`. Use `grpc` or `http/protobuf` and supply the base address. Aspire’s OTLP endpoint takes precedence for the main exporter when provided. The local AppHost supplies `OpenTelemetryOptions:Exporter:Prometheus:Endpoint` for the parallel metrics export.

The API supports version `1.0`. Clients can send the optional `X-Api-Version` header.

## Git workflow

Create a dedicated feature branch for every code, test, and documentation change. From the repository root, replace `short-description` with the name of your work.

```powershell
git fetch origin
git switch --no-track -c codex/short-description origin/main
```

Commit on that branch, push it with the following command, and open a pull request targeting `main`.

```powershell
git push -u origin codex/short-description
```

On GitHub, protect `main` by requiring a pull request and the **Full test suite** status check from GitHub Actions. Apply the requirements to administrators and other roles with bypass permissions. Select the check after its first run. A private repository needs a GitHub plan that supports protected branches. [Continuous integration spec](specs/continuous-integration.spec.md) · [GitHub branch protection](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/managing-a-branch-protection-rule)

## Build and test

For feature changes, run the affected tests locally. GitHub Actions runs the complete suites on pull requests targeting `main`, pushes to `main`, and merge queue checks.

The .NET build checks handwritten module and host C# for unused imports and requires imports outside namespaces. To fix both rules locally, run:

```powershell
dotnet format style Joelitaire.slnx --diagnostics IDE0005 IDE0065 --include src/Modules/ src/Host/ --exclude src/Host/Joelitaire.Migrations.SqlServer/
```

```powershell
dotnet build Joelitaire.slnx
npm --prefix src/web ci
npm --prefix src/web run build
npm --prefix src/web test -- "<affected-test-file>"
dotnet test "<affected-test-project>" --filter "<filter>"
```

Web unit tests stub API responses and can run without Docker. For SQL-backed .NET tests, set `JOELITAIRE_SOLO_TEST_SQL` and `JOELITAIRE_RACE_TEST_SQL` to a development SQL Server connection with permission to create and drop disposable test databases. Those cases skip when the corresponding setting is absent. The HTTP integration suite also uses disposable SQL Server databases and is enabled by `JOELITAIRE_SQL_TEST_CONNECTION`.

### Frontend coverage

From the repository root, run `npm.cmd --prefix src/web test` for the frontend unit and component tests or `npm.cmd --prefix src/web run test:coverage` to enforce **95% aggregate line coverage**. On macOS or Linux, use `npm` in place of `npm.cmd`. Tests use Vitest, React Testing Library, and MSW. Coverage includes handwritten TypeScript under `src/web/src`, including files the tests do not import. Test helpers, fixtures, and declarations are excluded. Open `src/web/coverage/index.html` for the HTML report.

### Install Joelitaire

Open the deployed HTTPS site on your phone. In Safari on iPhone, use **Share → Add to Home Screen**. In Chrome on Android, use the browser menu to install the app or add it to your home screen. Joelitaire opens in a standalone window when installed as a web app. Play requires a connection to the server. See the [web app spec](specs/web-app.spec.md).

On a phone, select a card to see its legal destinations. In portrait, the bottom toolbar keeps Undo and the clock in view. In landscape, larger Draw and waste controls sit above the foundations beside the tableau. The score, clock, and actions share a compact header. Open **More** to concede in either orientation.

## Browser end-to-end tests

The dedicated npm project in `src/Tests/Joelitaire.E2E` runs [Gherkin scenarios](src/Tests/Joelitaire.E2E/features/) in desktop Chromium for Single Player, both Exhibition modes, Daily Solo, Weekly Solo, and Ranked Race. The scenarios use real browser accounts, the API, SQL Server, and server-sent events. Player Exhibition, Daily Solo, and Ranked Race use two independent browser contexts. Separate mobile Chromium and WebKit projects check touch selection, and mobile Chromium also checks touch drag cancellation.

Install dependencies and Chromium from the repository root. Complete the [local HTTPS setup](#run-locally) and make sure Docker is running.

```powershell
npm.cmd --prefix src/web ci
npm.cmd --prefix src/Tests/Joelitaire.E2E ci
npm.cmd --prefix src/Tests/Joelitaire.E2E exec -- playwright install chromium webkit
```

Stop any running Joelitaire AppHost from this checkout, then start the E2E profile in its own terminal. Aspire manages one running instance per AppHost checkout.

```powershell
dotnet run --project src/Host/Joelitaire.AppHost --launch-profile e2e
```

The profile starts Vite at `https://localhost:5175`, enables all six tested game modes, and creates a disposable SQL Server container for the run. Its Aspire dashboard listens at `http://localhost:15810`. Open `/play/` and wait for the web app to show the sign-in screen, then run the tests from another terminal.

```powershell
npm.cmd --prefix src/Tests/Joelitaire.E2E test
```

The two race recovery scenarios wait for the real 15-second disconnect detection and 60-second reconnect grace period. The test runner uses the system trust store for HTTPS requests, including the local certificate installed by the setup script. Use `run test:list` to generate and list scenarios without starting a browser. Find results and failure traces under `src/Tests/Joelitaire.E2E/playwright-report`. Stop the E2E AppHost with `Ctrl+C` when finished.

### Password recovery browser test

The standard E2E profile disables email confirmation for gameplay scenarios. To exercise actual confirmation and password reset mail, start the isolated E2E profile with the recovery option in its own terminal.

```powershell
$env:BrowserTests__PasswordRecovery = 'true'
dotnet run --project src/Host/Joelitaire.AppHost --launch-profile e2e
```

This enables email confirmation on `https://localhost:5175` and assigns the disposable Mailpit inbox port `18026`. After the web app is ready, run the recovery-only browser scenario from a second terminal.

```powershell
$env:JOELITAIRE_E2E_PASSWORD_RECOVERY = 'true'
npm.cmd --prefix src/Tests/Joelitaire.E2E test
Remove-Item Env:JOELITAIRE_E2E_PASSWORD_RECOVERY
```

Stop the isolated AppHost and remove `BrowserTests__PasswordRecovery` from the launch shell before running regular gameplay E2E tests again.

### CodeQL analysis

The [CodeQL workflow](.github/workflows/codeql.yml) scans C# and JavaScript/TypeScript in separate jobs on pull requests to main, pushes to main, and merge groups. It also runs weekly and can be started manually in Actions. Review findings in GitHub's **Security → Code scanning** view. The required **Full test suite** check continues to report the backend, frontend, and browser test suites. [GitHub CodeQL advanced setup](https://docs.github.com/en/code-security/how-tos/scan-code-for-vulnerabilities/configure-code-scanning/configuring-advanced-setup-for-code-scanning)

### Backend coverage

Run `pwsh -File scripts/test-backend-coverage.ps1` with `JOELITAIRE_SQL_TEST_CONNECTION` set to a SQL Server login that can create and drop disposable test databases. The script merges unit and integration reports and enforces **95% line coverage** across handwritten backend modules, foundations, and hosts. Migration files, generated code, and test code are outside that calculation. Add `-ReportOnly` to inspect a coverage run without enforcing the threshold. Open the merged HTML report from the path printed by the script.

## Database migrations

SQL Server migrations and snapshots live in [Joelitaire.Migrations.SqlServer](src/Host/Joelitaire.Migrations.SqlServer), in one folder per context. Use the pinned EF CLI with `dotnet tool restore` before scaffolding. Review migration code and idempotent SQL before applying. [Migration authoring instructions](.agents/skills/create-migration/SKILL.md)

For a standalone database, provision the target first and supply `ConnectionStrings__joelitaire` through the environment or secret store. Run these commands from the repository root.

```powershell
dotnet run --project src/Host/Joelitaire.DbMigrator -- list-pending
dotnet run --project src/Host/Joelitaire.DbMigrator -- apply
```

`list-pending` previews EF Core migrations. `apply` runs the pending migrations and prepares Hangfire. Aspire runs `apply` automatically before the API. The API reports pending migrations through `/health`, while `/alive` checks process liveness. [SQL Server migrations spec](specs/database-migrations.spec.md)

## Administrator access

The account menu shows **Admin users** after the server authorizes the current account. The directory supports paginated username-prefix and exact-email searches and read-only details. The API checks SQL Server role membership on every admin request. Revocation takes effect on the next request, including from a session issued before the change.

### Assign and revoke the role

1. Apply database migrations using the separate migration identity. The migration creates the Administrator role, an audit table, and a stored procedure. It grants administrator-management execution only to the `JoelitaireAdminOperator` database role and creates a `JoelitaireApiRuntime` role with explicit denials for role-table writes and procedure execution. As the database administrator, add the API database user to this role in addition to its existing data-access roles.
2. Use an existing Joelitaire account with a confirmed email. Verify the person's identity out of band and match the immutable account ID to the confirmed email in a trusted account lookup. For the initial admin, a database administrator can verify the ID in `dbo.AspNetUsers`. Do not infer administrator access from an email address, username, OAuth account, or environment flag. In a shared environment, use a dedicated admin account and use an operator access policy or managed sign-in path that enforces MFA. App-native MFA is outside this release.
3. Have a database administrator add an individually attributable, preferably short-lived database user to `JoelitaireAdminOperator`. Run the command from a trusted operator workstation or approved one-off job with private DB access. The operator user needs the database role's procedure permission. Avoid granting table-write roles or schema privileges to that identity.

   ```sql
   ALTER ROLE [JoelitaireApiRuntime] ADD MEMBER [joelitaire-api-database-user];
   ALTER ROLE [JoelitaireAdminOperator] ADD MEMBER [approved-operator-database-user];
   ```

4. Inject `ConnectionStrings__joelitaireAdminOperator` into the command process from your operator secret store. Supply the exact target database in the connection string. Keep this credential outside API configuration, the API deployment Secret, migrations' normal connection settings, and source control. Run from the checkout or invoke the equivalent command on the published migrator. The command accepts the account ID as its only account input.

   ```powershell
   dotnet run --project src/Host/Joelitaire.DbMigrator -- admin grant '<account-id>'
   dotnet run --project src/Host/Joelitaire.DbMigrator -- admin revoke '<account-id>'
   ```

5. Verify the grant by opening **Admin users** as the intended account. After revocation, verify the directory returns `403` without signing that browser out. Arrange a second independently controlled administrator before revoking the final membership. Revoke temporary operator access after the change. A privileged reviewer can check `dbo.AdminRoleChanges` for the target account, grant or revocation, UTC timestamp, and SQL login and database user.

Keep the API SQL identity in its data read/write roles and `JoelitaireApiRuntime`, separate from the operator and migration identities. SQL administrators and database owners can change database permissions, so reserve those credentials for approved deployment and recovery work. Use the operator command to recover console access by granting another verified account. See the [administrator directory spec](specs/admin-directory.spec.md) for the access and verification contract.

## Production deployment

1. Serve the frontend and `/api` over the same public HTTPS origin. Configure the SQL Server connection, Redis when used, and a stable JWT signing key through your deployment settings. Run DbMigrator as a pre-deploy step with separate schema-change credentials. Start the API with runtime credentials after DbMigrator succeeds. The shared scoring cutover clears historical terminal scores while preserving outcomes, timing, and in-flight games. Stop the API before applying that cutover to a database that still needs it. [Scoring cutover](specs/scoring.spec.md#scoring-cutover)
2. For Google, Amazon and Apple sign-in, register the exact production `/api/account/google/callback`, `/api/account/amazon/callback` and `/api/account/apple/callback` URLs with their respective providers and configure matching origins, credentials, and enabled flags on the API. [Provider setup](#external-sign-in-providers)
3. Set `Support__Email` and `Support__OperatorName` in the API environment, approve the public privacy notice for the selected providers and jurisdiction, and verify the support mailbox. Follow the [retention and restore policy](specs/account-support.spec.md) before enabling public registration.
4. For email confirmation, configure `Mail__Host`, `Mail__Port`, and `Mail__From` for your provider. At startup, the API checks for a nonempty SMTP host, a port from 1 to 65535, and a valid sender mailbox. Add `Mail__Username` and `Mail__Password` through secrets if required. `Mail__UseTls=true` uses explicit STARTTLS. Verify delivery and configure any sender-domain DNS records your provider requires.
5. Persist the ASP.NET Core Data Protection key ring so confirmation links survive deployments. For multiple API replicas, configure shared key storage and a common application name. [ASP.NET Core Data Protection configuration](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/configuration/overview?view=aspnetcore-10.0)
6. Test email confirmation in staging, then set `Accounts__EmailConfirmation__Origin` to the public HTTPS origin to enable it. Verify that existing users can sign in to Profile, confirm or resend their email, and play. Verify password recovery and session invalidation on the same HTTPS origin. Verify that the assigned email stays read-only.

Keep Ranked Race on a single API instance until the deployment has one ordering authority per match. Realtime connections are process-local. [Ranked Race release spec](specs/ranked-race.spec.md#preview-and-release)

### Docker images and Helm

Set `JOELITAIRE_PUBLIC_ORIGIN` to the deployment's public HTTPS origin when building the web image. It sets canonical URLs, Open Graph URLs, and the URLs in `/sitemap.xml` and `/robots.txt`. For a standalone frontend build, pass the same value as an environment variable to `npm run build`. Local builds default to the local HTTPS origin. [Public site behavior](specs/public-site.spec.md)

The [production deployment spec](specs/production-deployment.spec.md) defines the container and Kubernetes release contract. Docker builds and Helm manifests are in the repository-root `deploy/` directory. Run release builds, deployment and environment verification manually. The chart does not install databases, Redis, an ingress controller, or a certificate issuer. Provision these separately with the selected provider. Local development continues to use Aspire.

Build from the repository root with a Linux Docker engine. Use the same immutable release tag for all three images. The Dockerfiles pin base-image manifests by digest. Refresh the tag and digest together after reviewing the upstream release, then rebuild and smoke-test all three images.

```powershell
docker build -f deploy/docker/web.Dockerfile --build-arg JOELITAIRE_PUBLIC_ORIGIN=https://solitaire.example.com -t registry.example.com/joelitaire-web:release-1 .
docker build -f deploy/docker/api.Dockerfile -t registry.example.com/joelitaire-api:release-1 .
docker build -f deploy/docker/migrator.Dockerfile -t registry.example.com/joelitaire-migrator:release-1 .
docker push registry.example.com/joelitaire-web:release-1
docker push registry.example.com/joelitaire-api:release-1
docker push registry.example.com/joelitaire-migrator:release-1
```

Create the target namespace and provision these resources in it before running Helm. Use your secret management tooling to populate the Secrets.

| Resource | Required contents |
|---|---|
| Runtime Secret | `ConnectionStrings__joelitaire`, `ConnectionStrings__cache`, `Auth__SigningKey`, optional SMTP and OAuth credentials named in `api.secretKeys` |
| Migration Secret | `ConnectionStrings__joelitaire` with schema-change permissions for the same database |
| Data Protection PVC | ReadWriteOnce persistent storage writable by UID/GID 1654, with appropriate encryption at rest and access controls |
| TLS Secret | TLS certificate and private key for the public ingress hostname |
| Registry pull Secret | Use for private images when the cluster has no managed registry pull identity. Reference it using `imagePullSecrets` in values. |

Copy [example-values.yaml](deploy/helm/joelitaire/example-values.yaml) to an environment-specific values file. Replace image references, secret names, key claim, public hostname and ingress class. The API's non-secret settings go under `api.env`, using .NET double-underscore names. The chart reads required connection strings and the signing key from the runtime Secret. List each configured SMTP or OAuth credential key under `api.secretKeys`. Each listed key must exist in the same Secret. Move server signing material and SMTP passwords out of `api.env` before upgrading. The chart sets API `AllowedHosts` and the health probe Host header to the exact `ingress.host` value. For staging, configure the public HTTPS origin for email confirmation and each enabled sign-in provider, and configure `Web__TrustedProxies__0` and subsequent indices with the actual ingress proxy IP addresses. Supply an environment-specific cache prefix for any shared Redis instance. Configure the ingress to redirect HTTP to HTTPS, support WebSocket upgrades, disable buffering for SSE and allow long-lived event streams. Controller-specific annotations belong in your environment values.

NetworkPolicies are enabled by default. Replace the example `networkPolicy.ingressFrom`, `sqlTo`, and `redisTo` peers. Use the controller's namespace and pod labels for ingress, and private IP ranges or pod selectors for dependencies. Check `dnsTo` against your cluster DNS. The API needs egress for any enabled OAuth, SMTP, or telemetry integration. Add only the required destinations and ports to `apiAdditionalEgress`. The migration Job gets its own DNS and SQL policy before the Helm hook starts. Use a CNI with NetworkPolicy enforcement. If you disable chart policies because another system manages them, verify that equivalent policies already cover all three workloads.

To enable Amazon and Apple for a registered production origin, extend the environment-specific Helm values with the provider identifiers. Supply `Authentication__Amazon__ClientSecret` and `Authentication__Apple__PrivateKey` in the existing runtime Secret through your secret management tooling.

```yaml
api:
  secretKeys:
    - Authentication__Amazon__ClientSecret
    - Authentication__Apple__PrivateKey
  env:
    Authentication__Amazon__Enabled: "true"
    Authentication__Amazon__Origin: "https://solitaire.example.com"
    Authentication__Amazon__ClientId: "<amazon-client-id>"
    Authentication__Apple__Enabled: "true"
    Authentication__Apple__Origin: "https://solitaire.example.com"
    Authentication__Apple__ClientId: "<apple-services-id>"
    Authentication__Apple__TeamId: "<apple-team-id>"
    Authentication__Apple__KeyId: "<apple-key-id>"
```

From the repository root, using Helm and kubectl configured for the intended cluster:

```powershell
helm lint deploy/helm/joelitaire -f deploy/helm/joelitaire/example-values.yaml
helm template joelitaire deploy/helm/joelitaire -f deploy/helm/joelitaire/example-values.yaml
helm upgrade --install joelitaire deploy/helm/joelitaire --namespace joelitaire -f environment-values.yaml --wait --timeout 15m
kubectl -n joelitaire rollout status deployment/joelitaire-api
kubectl -n joelitaire rollout status deployment/joelitaire-web
```

A pre-install or pre-upgrade migration Job must succeed before Helm updates the application. On a new environment, create the database first. A failed Job is retained for inspection with `kubectl -n joelitaire logs job/joelitaire-migrate`. For incompatible migrations, including the shared scoring cutover, take a verified backup and scale the API to zero before upgrading. Helm rollback only restores workload configuration and images; confirm schema compatibility before rolling back or restore the database from a verified backup under the maintenance procedure.

One API replica is enforced by the initial chart. Web replicas can scale independently. Keep the signing key and externally provisioned Data Protection claim across release upgrades and reinstalls. The chart leaves preview modes off unless explicitly enabled. The staging smoke and recovery tests in the deployment spec must pass before registration opens.

### Deploy to Azure

This walkthrough uses Azure Kubernetes Service (AKS), private Azure Container Registry (ACR), Azure SQL Database, and Azure Managed Redis. It deploys the existing Helm chart with one API replica and one public HTTPS hostname. Run it first in a staging resource group. You need Azure CLI, Bash, Helm, kubectl, a DNS zone you can edit, a certificate for the chosen hostname, and permission to create Azure resources and assign registry pull access.

#### 1. Create the network, registry, and cluster

Run these commands from the repository root. Replace the subscription, registry name, and public hostname. Choose a region that offers your required SKUs and adjust the example address ranges to avoid overlap with any connected networks.

```bash
az login
az account set --subscription '<subscription-id>'

rg=joelitaire-staging
region=eastus2
registry='<globally-unique-acr-name>'
cluster=joelitaire-staging
site='staging.solitaire.example.com'

az group create --name "$rg" --location "$region"
az network vnet create --resource-group "$rg" --name joelitaire-vnet \
  --address-prefixes 10.42.0.0/16 --subnet-name aks --subnet-prefixes 10.42.0.0/22
az network vnet subnet create --resource-group "$rg" --vnet-name joelitaire-vnet \
  --name private-endpoints --address-prefixes 10.42.4.0/24
subnet=$(az network vnet subnet show --resource-group "$rg" --vnet-name joelitaire-vnet \
  --name aks --query id -o tsv)

az acr create --resource-group "$rg" --name "$registry" --sku Basic --role-assignment-mode rbac
az aks create --resource-group "$rg" --name "$cluster" --node-count 2 \
  --enable-managed-identity --network-plugin azure --network-plugin-mode overlay \
  --network-dataplane cilium \
  --vnet-subnet-id "$subnet" --attach-acr "$registry" --generate-ssh-keys
az aks get-credentials --resource-group "$rg" --name "$cluster"
kubectl config current-context
kubectl create namespace joelitaire
```

The example uses ACR's registry-wide RBAC mode so AKS can attach it directly. For an existing ABAC-enabled registry, assign the repository-reader role to the AKS kubelet identity instead. [AKS to ACR integration](https://learn.microsoft.com/en-us/azure/aks/cluster-container-registry-integration)

#### 2. Provision private SQL and Redis

1. In the Azure portal, create an **Azure SQL Database** named `joelitaire` on a logical server in the same region. Under networking, create a private endpoint in `joelitaire-vnet/private-endpoints`, integrate it with the `privatelink.database.windows.net` private DNS zone linked to the VNet, and disable public access. Use a SQL client on a connected network to administer the database. [Azure SQL private endpoint](https://learn.microsoft.com/en-us/azure/azure-sql/database/private-endpoint-overview)
2. Connect as the provisioning administrator to the `joelitaire` database. Create two contained users with separate passwords from your secret store. These grants give the migration Job database-wide DDL rights and give the API data read/write access, including to the Hangfire schema. Use the target database's normal server hostname in both connection strings so TLS validation and private DNS work. [Azure SQL database users](https://learn.microsoft.com/en-us/azure/azure-sql/database/logins-create-manage)

   ```sql
   CREATE USER [joelitaire_migrator] WITH PASSWORD = '<migration-password>';
   CREATE USER [joelitaire_api] WITH PASSWORD = '<runtime-password>';
   ALTER ROLE db_owner ADD MEMBER [joelitaire_migrator];
   ALTER ROLE db_datareader ADD MEMBER [joelitaire_api];
   ALTER ROLE db_datawriter ADD MEMBER [joelitaire_api];
   ```

   Use this shape for each connection string with its corresponding credentials. Quote or escape password delimiters according to SQL client connection-string rules.

   ```text
   Server=tcp:<server>.database.windows.net,1433;Database=joelitaire;User ID=<user>;Password=<password>;Encrypt=True;TrustServerCertificate=False
   ```

3. Create **Azure Managed Redis**. Under networking, add a private endpoint in the same private-endpoint subnet, link the suggested private DNS zone to the VNet, and disable public access. Enable access-key authentication for this deployment and store the key in your secret store. The current chart supplies a StackExchange.Redis connection string. Use the portal's normal cache hostname and TLS port `10000`. [Azure Managed Redis private networking](https://learn.microsoft.com/en-us/azure/redis/private-link)

   ```text
   <cache>.<region>.redis.azure.net:10000,password=<access-key>,ssl=true
   ```

4. Record the SQL and Redis private endpoint IPs. Set the Azure SQL connection policy to **Proxy** for the chart's SQL TCP 1433 rule, and verify from the cluster that both service hostnames resolve to private addresses and accept connections on the expected ports. Keep the SQL administrator credential separate from the deployment credentials.

#### 3. Build and push the release images

Use one immutable tag for all three images. Run from a clean checkout of the release commit. This example uses a Git commit tag and builds in ACR, so Docker is unnecessary on the deployment workstation.

```bash
tag="$(git rev-parse --short=12 HEAD)"
acr_host="$(az acr show --resource-group "$rg" --name "$registry" --query loginServer -o tsv)"
for image in web api migrator; do
  az acr build --registry "$registry" --platform linux/amd64 \
    --file "deploy/docker/$image.Dockerfile" --image "joelitaire-$image:$tag" . || exit 1
done
```

#### 4. Configure public HTTPS and persistent key storage

Install a Kubernetes Ingress controller. This example uses Traefik with the Kubernetes Ingress provider and an Azure public IP. The example pins Traefik chart version 43.4.0.

```bash
node_rg="$(az aks show --resource-group "$rg" --name "$cluster" --query nodeResourceGroup -o tsv)"
az network public-ip create --resource-group "$node_rg" --name joelitaire-ingress \
  --sku Standard --allocation-method Static

cat > traefik-azure.yaml <<'YAML'
service:
  spec:
    type: LoadBalancer
  annotations:
    service.beta.kubernetes.io/azure-pip-name: joelitaire-ingress
    service.beta.kubernetes.io/azure-load-balancer-tcp-idle-timeout: "30"
ports:
  web:
    http:
      redirections:
        entryPoint:
          to: websecure
          scheme: https
          permanent: true
ingressClass:
  enabled: true
  isDefaultClass: false
providers:
  kubernetesIngress:
    enabled: true
    strictPrefixMatching: true
YAML

helm repo add traefik https://traefik.github.io/charts
helm repo update
helm upgrade --install traefik traefik/traefik --version 43.4.0 \
  --namespace traefik --create-namespace -f traefik-azure.yaml --wait
kubectl -n traefik get service traefik
az network public-ip show --resource-group "$node_rg" --name joelitaire-ingress --query ipAddress -o tsv
```

Point the hostname's DNS A record to the returned address. Use a certificate valid for `$site`, with its full chain in the PEM file. Track its renewal and update the TLS Secret before expiry. [Traefik Kubernetes configuration](https://doc.traefik.io/traefik/setup/kubernetes/)

```bash
kubectl -n joelitaire create secret tls joelitaire-tls \
  --cert=/secure/fullchain.pem --key=/secure/privkey.pem

kubectl apply -f - <<'YAML'
apiVersion: v1
kind: PersistentVolumeClaim
metadata:
  name: joelitaire-keys
  namespace: joelitaire
spec:
  accessModes: [ReadWriteOnce]
  storageClassName: managed-csi
  resources:
    requests:
      storage: 1Gi
YAML
```

The disk claim can stay pending until the first API pod is scheduled. Keep the claim across releases and include it in your backup procedure. The chart mounts it with group ID 1654. [AKS Azure Disk storage](https://learn.microsoft.com/en-us/azure/aks/azure-disk-volume)

#### 5. Create Secrets and set Helm values

Populate two protected environment files outside the checkout from your secret store, with one `KEY=value` per line. The runtime file contains `ConnectionStrings__joelitaire` for the API user, `ConnectionStrings__cache`, and `Auth__SigningKey` as the Base64 encoding of at least 32 random bytes. Reuse the signing key across releases. Include SMTP or OAuth credentials here when needed. The migration file contains only `ConnectionStrings__joelitaire` for the migration user.

```bash
kubectl -n joelitaire create secret generic joelitaire-runtime \
  --from-env-file=/secure/joelitaire-runtime.env
kubectl -n joelitaire create secret generic joelitaire-migration \
  --from-env-file=/secure/joelitaire-migration.env
kubectl -n traefik get pods -l app.kubernetes.io/name=traefik -o wide
```

Use the actual ingress source IPs seen by the API for `Web__TrustedProxies__0`, `Web__TrustedProxies__1`, and subsequent entries. With direct Traefik pod-to-API routing, use the Traefik pod IPs. Refresh the entries after ingress pods are replaced and verify HTTPS origin handling before resuming traffic.

```bash
sql_private_ip='<sql-private-endpoint-ip>'
redis_private_ip='<redis-private-endpoint-ip>'
cat > azure-values.yaml <<YAML
images:
  web: $acr_host/joelitaire-web:$tag
  api: $acr_host/joelitaire-api:$tag
  migrator: $acr_host/joelitaire-migrator:$tag
ingress:
  className: traefik
  host: $site
  tlsSecret: joelitaire-tls
  annotations:
    traefik.ingress.kubernetes.io/router.entrypoints: websecure
    traefik.ingress.kubernetes.io/router.tls: "true"
api:
  runtimeSecret: joelitaire-runtime
  dataProtectionClaim: joelitaire-keys
  env:
    Web__TrustedProxies__0: "<actual-ingress-source-ip>"
    Cache__Prefix: "joelitaire:staging:"
    Support__Email: "<support-mailbox>"
    Support__OperatorName: "<operator-name>"
migration:
  secret: joelitaire-migration
networkPolicy:
  ingressFrom:
    - namespaceSelector:
        matchLabels:
          kubernetes.io/metadata.name: traefik
      podSelector:
        matchLabels:
          app.kubernetes.io/name: traefik
  sqlTo:
    - ipBlock:
        cidr: $sql_private_ip/32
  redisTo:
    - ipBlock:
        cidr: $redis_private_ip/32
  redisPort: 10000
YAML
```

Replace the placeholders and add any other ingress source IPs before deploying. AKS pulls the private images with its kubelet identity, so this example leaves `imagePullSecrets` empty. Configure an external SMTP service and any [sign-in providers](#external-sign-in-providers) before enabling them. Add their credential keys under `api.secretKeys` and their approved network destinations to `networkPolicy.apiAdditionalEgress`. For providers with changing IP addresses, use a supported FQDN-aware egress policy or an approved egress proxy. Verify SMTP, OAuth, and telemetry connectivity from the API pod.

#### 6. Deploy, verify, and rehearse recovery

```bash
helm lint deploy/helm/joelitaire -f azure-values.yaml
helm template joelitaire deploy/helm/joelitaire --namespace joelitaire -f azure-values.yaml
helm upgrade --install joelitaire deploy/helm/joelitaire --namespace joelitaire \
  -f azure-values.yaml --wait --timeout 15m
kubectl -n joelitaire rollout status deployment/joelitaire-api
kubectl -n joelitaire rollout status deployment/joelitaire-web
curl --fail --silent --show-error "https://$site/" >/dev/null
```

The Helm hook runs DbMigrator before installing or updating the workloads. After the first successful migration, add the API database principal to `JoelitaireApiRuntime` before assigning any administrators. Follow the [administrator access procedure](#administrator-access). If the hook fails, inspect `kubectl -n joelitaire logs job/joelitaire-migrate`. To test API health directly, run `kubectl -n joelitaire port-forward svc/joelitaire-api 8080:80` and request `curl --fail -H "Host: $site" http://localhost:8080/health` from another terminal. Then sign in through the public hostname, save and resume a game after restarting the API, and verify live multiplayer events and any email or OAuth flows you enabled. Rehearse SQL point-in-time restore and keep the Helm values, signing key, and Data Protection volume recoverable. Before an incompatible migration, follow the backup and downtime steps in [Docker images and Helm](#docker-images-and-helm). [Production verification](specs/production-deployment.spec.md#verification)

### Verify Azure security controls

Complete these checks against staging, then repeat them against the target cluster before opening production traffic. Record the Azure resource IDs, release, date, and pass or fail status. Keep connection strings, key contents, and Secret payloads out of the evidence.

#### SQL runtime least privilege

1. Verify the API's runtime Secret and migration Secret use different identities for the same database. From a private SQL client, connect as the API SQL identity using its actual deployment credentials. Run the following read-only check in the Joelitaire database.

   ```sql
   SELECT DB_NAME() AS TargetDatabase,
          USER_NAME() AS DatabaseUser,
          IS_ROLEMEMBER(N'JoelitaireApiRuntime') AS RuntimeRestrictionRole,
          IS_ROLEMEMBER(N'JoelitaireAdminOperator') AS AdminOperatorRole,
          IS_ROLEMEMBER(N'db_owner') AS DatabaseOwner,
          IS_ROLEMEMBER(N'db_ddladmin') AS DdlAdmin,
          HAS_PERMS_BY_NAME(DB_NAME(), N'DATABASE', N'CREATE TABLE') AS CanCreateTable,
          HAS_PERMS_BY_NAME(N'dbo', N'SCHEMA', N'ALTER') AS CanAlterDbo,
          HAS_PERMS_BY_NAME(N'dbo.AspNetUsers', N'OBJECT', N'SELECT') AS CanReadUsers,
          COALESCE(HAS_PERMS_BY_NAME(N'dbo.AspNetUserRoles', N'OBJECT', N'INSERT'), 0) AS CanGrantRole,
          COALESCE(HAS_PERMS_BY_NAME(N'dbo.AspNetUserRoles', N'OBJECT', N'DELETE'), 0) AS CanRevokeRole,
          COALESCE(HAS_PERMS_BY_NAME(N'dbo.SetJoelitaireAdministrator', N'OBJECT', N'EXECUTE'), 0) AS CanRunAdminCommand;
   ```

2. Require `RuntimeRestrictionRole` and `CanReadUsers` to be 1. Require the operator, owner, DDL, and role-modification columns to be 0. As a DBA, confirm the protected objects exist and inspect inherited grants, including group memberships and any direct grants. Compare the deployed permissions with what the API needs for gameplay, Identity, eventing, and Hangfire. The example data reader and writer roles are database-wide. Narrow them to the required schemas or objects if your environment requires finer control, then repeat the smoke tests. [SQL Server effective permissions](https://learn.microsoft.com/en-us/sql/t-sql/functions/has-perms-by-name-transact-sql)
3. Run a sign-in, saved-game write and resume, and background job using the deployed runtime identity. Verify that the migration Job reaches the same database with its separate credential. In staging, use the runtime credential to invoke the admin command and verify SQL denies execution before any role change.

#### Kubernetes Secret encryption

Check the AKS security profile without reading any Kubernetes Secret values.

```bash
az aks show --resource-group "$rg" --name "$cluster"   --query 'securityProfile.{kms:azureKeyVaultKms,envelope:kubernetesResourceObjectEncryptionProfile}' -o json
```

Compare the result with the current AKS KMS documentation for the selected platform-managed or customer-managed mode. Confirm the configured Kubernetes-object or Key Vault KMS encryption is enabled. Azure storage encryption is a separate layer. For customer-managed keys, verify the expected vault and key, rotation, and cluster identity access. After enabling or rotating KMS, follow the platform procedure for existing objects and validate Secret reads and writes in staging without dumping their content. If the profile lacks the configured KMS mode, record Kubernetes-object encryption as pending. [Configure and verify AKS KMS](https://learn.microsoft.com/en-us/azure/aks/kms-data-encryption)

#### Data Protection key-ring encryption and recovery

Check the disk backing the key claim. These commands assume the Azure Disk CSI storage class in this guide. If you use another storage provider, record its equivalent encryption settings and backup protection.

```bash
pv="$(kubectl -n joelitaire get pvc joelitaire-keys -o jsonpath='{.spec.volumeName}')"
disk_id="$(kubectl get pv "$pv" -o jsonpath='{.spec.csi.volumeHandle}')"
az disk show --ids "$disk_id"   --query '{encryptionType:encryption.type,diskEncryptionSetId:encryption.diskEncryptionSetId}' -o json
```

Confirm the expected disk encryption type, disk encryption set if applicable, and equivalent protection on snapshots and backups. The chart persists the key ring on the mounted volume. If policy requires the key files themselves to be encrypted, record that control separately and configure a supported ASP.NET Core key encryptor before launch. Verify the configured encryptor and a newly generated protected key without displaying key XML. Retain access to old encryption keys during rotation and recovery. In staging, issue an email confirmation or recovery link, replace the API pod, and redeem the link. Repeat after restoring a test copy of the key claim. [Azure managed disk encryption](https://learn.microsoft.com/en-us/azure/virtual-machines/disk-encryption) · [ASP.NET Core Data Protection key encryption](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/implementation/key-encryption-at-rest)

#### Post-deployment checklist

- Record image digests, verify all three containers run as their configured UID and GID, and check that the root filesystem is read-only. Confirm writes still work in `/tmp` and for the API key claim.
- Confirm the ingress hostname serves the site and API, an unexpected Host header is rejected by the API, and all readiness and liveness probes pass.
- With policies enforced, verify traffic reaches the workloads from the ingress. Confirm an unrelated pod cannot reach either workload. Test DNS, SQL, Redis and enabled integrations from the actual API pod, and confirm an unapproved egress destination is blocked.
- On a staging install and upgrade, verify the network policy exists before the migration Job and a failed migration blocks the release. Verify SQL permissions using the deployed identities.
- Confirm HTTPS, long-lived SSE and WebSocket connections, email recovery where enabled, continued access to the key claim across a restart, and restore from encrypted backup. Record both encryption checks independently.

### Deploy custom decks and artwork

Keep source artwork and generated releases in private storage. Authorized maintainers can find the project's source sheets, individual source PNGs, and deployable sprites in [joelitaire-assets](https://github.com/joskraps/joelitaire-assets). Record which asset commit goes with each application release. Publish preview JPEGs with the web app and provision playable files from the private repository's `release/` directory.

1. Pick a stable lowercase deck ID, such as `example-deck`. For a new ID, register its name, face background, and both suit colors in `src/web/src/features/gameplay/deck-themes/deckThemes.ts` and allow the same ID in `src/Modules/Accounts/Features/DeckThemes/ReadDeckArtworkEndpoint.cs`. Check both suit colors against the card background using the artwork rule, and record the same colors in the private release's `palettes.json`. New illustrated decks registered this way use the existing supporter entitlement. For an artwork refresh, reuse the existing ID.
2. Add `<deck-id>-preview.jpg` to `src/web/public/deck-themes/`. Keep the source back and illustrations in a private directory. Name them `<deck-id>-back.png` and `<deck-id>-<rank>-<suit>.png`, with a file for each court card. Follow the [artwork rule](specs/deck-themes.spec.md#card-artwork-creation) for grid order, ace artwork, and the 52-card review.
3. Install the [browser test dependencies and Chromium](#browser-end-to-end-tests), then run the packer from the repository root. It copies each back and writes a 4×4 `<deck-id>-faces.webp`. The example paths are outside the public web root.

   ```powershell
   node scripts/pack-deck-artwork.cjs C:/private/joelitaire/deck-sources C:/private/joelitaire/deck-release
   ```

4. Put both files for every offered deck in the API artwork directory before rolling out the release. For local Aspire, use `src/Host/Joelitaire.Api/deck-artwork/`. For Docker, add a read-only mount such as `--mount "type=bind,source=C:/private/joelitaire/deck-release,target=/app/deck-artwork,readonly"` to the API container. For Kubernetes, populate an existing PVC in the release namespace with your storage tooling, place the files at the claim root, and grant API UID/GID 1654 read access. Set the claim name in the environment values file.

   ```yaml
   api:
     deckArtworkClaim: joelitaire-deck-artwork
   ```

5. For new deck IDs or changed public previews, build and publish the updated web and API images as part of the [release procedure](#docker-images-and-helm), then roll out the release. If only the private artwork changed, replace both private files on the existing mount using your storage tooling. Keep old copies in private storage for rollback.
6. Verify on the target environment that the preview loads publicly, an unauthenticated request to `/api/account/deck-themes/<deck-id>/faces` gets `401`, and a signed-in free player gets `403` for the back and sheet. With a supporter account, select the deck under **Profile → Appearance**, load a deal, and check the back, face sprites, and indices at desktop and phone widths.
