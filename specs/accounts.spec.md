# Player accounts

Players register with a username and password, then sign in from the account screen and sign out from the Home account menu. Registration signs the player in and opens [Home](player-home.spec.md). An invalid sign-in shows a generic error. The browser checks for an existing session on reload and shows a retry option if the session check fails.

Store accounts in SQL Server using ASP.NET Identity, with hashed passwords and lockout after repeated failures. A signed JWT in an HttpOnly same-site cookie identifies the browser session. Mutating browser API requests include a custom header to prevent cross-origin form submissions. Sign-out clears the cookie. The token expires after one hour. Local development sessions also expire on API restart unless a signing key is configured.

Solo game creation, reads, and actions require an authenticated player. Games belong to their creator. Another player receives a not-found response for an existing game they do not own. The tab associates its saved deal with the signed-in account. SQL Server stores games and results. See the [saved solo games spec](solo-persistence.spec.md).

Verify registration, sign-in, sign-out, session restoration, and invalid credentials through UI unit tests with stubbed API responses. Verify with the local SQL Server that a registered player can sign in again and a different player cannot access their game.

The account menu opens a Profile page with separate forms for changing the display name and password. Each form saves independently and shows its own feedback. The display name is an optional, trimmed label up to 64 characters and falls back to the username when blank. It does not change the sign-in username. Account changes apply to the signed-in player only. Password changes require the current password and a new password meeting the account password rules. The UI asks for confirmation of the new password, clears the form after success, and shows errors near the form. Verify account-menu keyboard access and authenticated settings updates through the UI tests.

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
