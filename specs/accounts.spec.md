# Player accounts

Players register with a username and password, then sign in from the account screen and sign out from the Home account menu. Registration signs the player in and opens [Home](player-home.spec.md). An invalid sign-in shows a generic error. The browser checks for an existing session on reload and shows a retry option if the session check fails. A known signed-out session refresh preserves the sign-in form and entered credentials.

Store accounts in SQL Server using ASP.NET Identity, with hashed passwords and lockout after repeated failures. A signed JWT in an HttpOnly same-site cookie identifies the browser session. Mutating browser API requests include a custom header to prevent cross-origin form submissions. Sign-out clears the cookie. The token expires after one hour. Local development sessions also expire on API restart unless a signing key is configured.

Solo game creation, reads, and actions require an authenticated player. Games belong to their creator. Another player receives a not-found response for an existing game they do not own. The tab associates its saved deal with the signed-in account. SQL Server stores games and results. See the [saved solo games spec](solo-persistence.spec.md).

Verify registration, sign-in, sign-out, session restoration, and invalid credentials through UI unit tests with stubbed API responses. Verify with the local SQL Server that a registered player can sign in again and a different player cannot access their game.

The account menu opens a Profile page with separate forms for changing the display name and password. Each form saves independently and shows its own feedback. The display name is an optional, trimmed label up to 64 characters and falls back to the username when blank. It does not change the sign-in username. Account changes apply to the signed-in player only. Password changes require the current password and a new password meeting the account password rules. The UI asks for confirmation of the new password, clears the form after success, and shows errors near the form. Verify account-menu keyboard access and authenticated settings updates through the UI tests.

See [abuse protection](abuse-protection.spec.md#limits) for registration limits and retry behavior.

## External provider availability

The API reads `Authentication:<Provider>:Enabled` at startup. A disabled provider stays hidden on Sign In, Registration, and Profile. The API rejects attempts to start, complete, or link through that provider. Disabling a provider retains linked identities and already-issued Joelitaire sessions. Password sign-in remains available to accounts with a local password.

Google defaults to enabled when its credentials and HTTPS origin are configured, which preserves existing deployments. `Authentication:Google:Enabled=false` overrides those credentials. Apple and Amazon default to disabled. Their flags reserve independent rollout settings. Setting either to `true` before its integration ships leaves it unavailable and logs a startup warning.

Verify Google availability with credentials present and the flag both on and off. With the flag off, verify that its start, callback, completion, and linking routes return 404.

## Google sign-in

When Google is configured, sign-in and registration offer Continue with Google. If the player opened Joelitaire at another URL, the button takes them to the configured Google origin. An existing Google link signs the player into the same Joelitaire account. A first-time Google player chooses a unique Joelitaire username. The server stores the Google provider identity in the existing Identity logins table and issues the normal Joelitaire session cookie.

Profile lets a signed-in player explicitly link Google after a recent sign-in. The callback must be completed by that same signed-in account. Google identities belong to one Joelitaire account. If an unlinked Google identity reports a verified email matching a confirmed Joelitaire email, the sign-in flow asks for the existing Joelitaire username and password before linking. Email alone does not authorize linking or merge accounts. An account created with Google can link by signing in with Google. Password change applies only to accounts that have a local password.

Show cancellation and failure feedback, and keep local sign-in available. Provider credentials are API-only. Verify feature availability, first-time account creation, repeat sign-in, linking without changing the account ID, and cancellation or invalid callback handling.
## Email and confirmation

Profile lets a player add or replace their email address. A registration email is used immediately if provided. A new or changed address stays unconfirmed until the player verifies it. When Accounts:EmailConfirmation:Origin is configured with a working SMTP sender, send a confirmation link when the address is first saved and offer resend. Confirmation links expire, and a link for a replaced address cannot confirm the new address. Until confirmed, a player can sign in for account setup and sign out. Game modes, game data, history, and realtime entry points require confirmation. Existing accounts can add or verify an email through Profile.

Players can link explicitly from Profile or prove ownership of a matching account during Google sign-in. When confirmation is required, linking needs a confirmed profile email that matches the verified address reported by Google. A confirmed email match is a prerequisite for linking during sign-in. The player must authenticate the matching account. A new Google account can start with its verified Google address as the profile email and follows Joelitaire’s confirmation policy.

## Password recovery

When email confirmation and SMTP are configured, Sign in offers Forgot password. A signed-out player submits their Joelitaire username. Send a password reset link only to the confirmed address on an account with a local password. Return the same generic success response for existing, unknown, unconfirmed, email-less, Google-only, and undeliverable accounts. Require the normal account request header and IP rate limit. When email confirmation is disabled, recovery is unavailable and the recovery screen explains that.

The email uses the configured HTTPS application origin and the hash route `#reset-password`, with the account ID and protected Identity reset token. Tokens expire after 24 hours. Opening the link does not consume it. The player enters and confirms a new password of 12–128 characters. Reject invalid, expired, replayed, mismatched-account and superseded tokens. Changing the account email or password invalidates prior reset tokens. Concurrent submissions of the same valid token can succeed once. Google-only accounts continue to sign in using Google.

A successful reset also clears the account lockout and failed sign-in count. After a successful reset, clear the submitting browser's session cookie and require a fresh sign-in. Existing JWT sessions for that account become invalid, including new authenticated API requests and realtime connections. Bind issued JWTs to the durable Identity security stamp. Previously issued JWTs without a stamp require a fresh sign-in after this release. A signed-in player changing their password or email retains their current session with its original issuance and expiry, while sessions with the prior stamp expire. Never send the token or password through Redux action state or query parameters sent to the API.

Verify generic request responses, delivery failure, disabled configuration, malformed requests, unconfirmed and Google-only accounts, valid reset, replay, mismatched and expired tokens, simultaneous redemption, lockout recovery, old-password rejection, old-session rejection, and new-password sign-in. The [HTTP integration tests](../src/Tests/Joelitaire.Integration.Tests/PasswordRecoveryTests.cs) use disposable SQL Server databases, captured messages, and independent browser-session cookies. Verify the UI through the normal [AccountGate entry point](../src/web/src/features/accounts/AccountGate.test.tsx), including password mismatch, malformed links, failure feedback and links back to sign-in. Before releasing, verify actual mail delivery and reset links on the public HTTPS staging origin.

The [password recovery browser scenario](../src/Tests/Joelitaire.E2E/features/password-recovery.feature) uses the opt-in isolated Aspire mail configuration to confirm an email and follow a real Mailpit reset link through the browser. It verifies that the other signed-in browser loses its session and the player can sign in with the new password.

### Recovery verification

On December 21, 2026, the SQL Server HTTP suite passed account recovery, rate limiting, request-header protection, expiration, simultaneous redemption, lockout recovery, session invalidation including an open SSE stream, and email/password changes. The backend suite passed 110 tests without skips and achieved 96.43% aggregate line coverage. The browser-component suite passed 109 tests with 95.38% aggregate line coverage and the production frontend build succeeded. All 20 existing desktop and mobile browser scenarios passed, and the recovery-only browser scenario passed through real Mailpit delivery and two independent sessions. Verification with the selected staging SMTP provider and public HTTPS origin remains pending.

## Account deletion

Profile includes Delete account, including when email confirmation restricts gameplay. Explain that deletion permanently removes the player's account, saved games, personal results and social connections. Require explicit typing of DELETE and the current password for an account with a local password. For a Google-only account, require a sign-in within the previous ten minutes. The authenticated player's account ID is the sole deletion target. The endpoint requires the normal account request header, authorization and account rate limit. Invalid confirmation, incorrect password or stale sign-in preserves the account and gameplay records. Incorrect passwords count toward normal account lockout.

Delete the Identity user, claims, logins and tokens, all Solo games and command receipts, earned Solo badges, completion outbox payloads and matching inbox records, Bot Exhibition games and receipts, friendship requests and relationships, direct invitations, online presence and ranked queue entry. Requeue the other member of a pending ranked offer at their existing queue position. Shared challenge and daily deal definitions remain available.

Cancel unstarted multiplayer rooms and discard unfinished Player Exhibition games without producing a result. Void unfinished Ranked Race matches and mark active co-op or shared-board competition as abandoned, with no competitive win or badge. Remove command receipts for deleted data and unfinished shared matches affected by deletion. Keep completed shared match outcomes for other participants, replacing the deleted player ID with a randomly generated anonymous identifier that has no retained mapping to the deleted account. Preserve each remaining player's scores, history and earned achievements; render a deleted Exhibition opponent as Deleted player. Exclude anonymous identifiers from Ranked standings and placement awards, so remaining rankings recalculate. Delete shared rooms with no remaining real participant.

Commit account and gameplay cleanup within one SQL transaction. Serialize deletion against admitted API operations and background match/event processing in the supported single API instance so concurrent requests cannot recreate removed data. Disconnect the deleted player's realtime streams, invalidate every JWT and clear the submitting browser's cookie after commit. Other affected players refresh their current data on reconnect. The deleted username and linked provider identity become available for a new account with a new ID. Deletion cannot be undone from the UI. Failed cleanup rolls back the entire operation. Backup and operational log retention remains a separate production policy decision in the readiness plan.

After success, clear the deleted player's saved-deal link and cached browser account data, then return to the sign-in screen. Show explicit confirmation, pending and failure states. Verify wrong password/confirmation, Google-only recent sign-in, unauthorized and concurrent requests, deletion of private data, revocation of previous sessions, account isolation, cancelled or anonymized multiplayer records, ranked queue recovery and standings, repeat submission, and reuse of the old username without inheriting data.

The [account deletion browser scenario](../src/Tests/Joelitaire.E2E/features/account-deletion.feature) verifies permanent deletion through Profile and registration with the released username.

### Account deletion verification

On December 21, 2026, the SQL Server HTTP suite verified private-data removal, anonymous shared history, ranked queue recovery and standings, Google-only recent sign-in, concurrent deletion, session revocation, and transactional rollback. The backend suite passed 117 tests without skips with 96.43% aggregate line coverage. The frontend suite passed 113 tests with 95.62% line coverage and the production frontend build succeeded. All 21 regular desktop and mobile browser scenarios passed, including account deletion and registration with the released username. The existing SQL Server schema supports deletion without a migration.

## Account support and privacy

See [account support, privacy and retention](account-support.spec.md) for public pages, contact configuration and the production retention policy.

When a known signed-out session refreshes, preserve the sign-in form and entered credentials until authentication changes or the player navigates away.
