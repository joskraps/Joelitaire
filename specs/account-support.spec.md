# Account support, privacy and retention

**Status — Implemented application surfaces and social-data cleanup. Operational launch verification pending.**

## Player experience

Support and Privacy are public routes accessible before authentication, during email confirmation restrictions, and from the account menu. Support uses `Support:Email` (a public mailbox address) and Privacy identifies `Support:OperatorName`. The anonymous `GET /api/account/support` exposes only these public settings. Missing or invalid contact configuration is clearly indicated, and the pages remain readable if the request fails. Support links to password recovery and describes confirmation, account deletion, privacy requests, and game disputes. Never solicit passwords, reset links, or session tokens.

Privacy describes account and provider identity, game and social data, session storage, operational data, purposes, recipients, deletion and contact. It includes Google, Amazon and Apple account identifiers where linked, explains that the Joelitaire email is independent of provider emails and fixed after assignment, and identifies all three optional sign-in processors and the protected Apple refresh token retained for revocation on deletion. The production operator must approve the notice for applicable jurisdictions and actual providers before public registration.

## Retention policy

| Records | Retention and purpose |
|---|---|
| Identity, account profile, saved games, personal results, achievements and friendships | While the account exists to deliver the service. Apply the account deletion specification on request. |
| Completed shared results | Retain anonymous historical results for remaining players after deletion. |
| Presence and game invitations | Purge presence 24 hours after last activity and invitations 24 hours after expiration, using an hourly application worker. Recent and active records remain available. |
| Event processing records and operational job state | Retain while necessary for reliable delivery, deduplication and recovery. Review quarterly and define safe expiry before pruning durable receipts. |
| SQL backups | Target 30 days, encrypted and access restricted. |
| Logs and traces | Target 30 days, restricted access and no credentials or reset tokens. |
| Metrics | Target 90 days for operational trends. |
| Support correspondence | Target 90 days after resolution, unless a documented legal obligation requires longer. |

The targets for backups, telemetry and support are production operator requirements. Configure and verify expiry in the chosen services. Review retention quarterly and on changes to processing or providers.

## Support and restore procedure

Assign an operator to monitor the mailbox, acknowledge requests, verify identity using the existing account or verified email, and escalate abuse or disputed outcomes using the room identifier and UTC time. Handle privacy access, correction and deletion requests under the applicable law. Do not disclose another player's private information, ask for credentials, or edit contested results without evidence and an audited decision.

Keep a restricted deletion journal independent of the SQL backup lifecycle with only necessary account identifiers and deletion timestamps. Before accepting public registrations, implement and rehearse capture and replay of deletions after restoring an older backup. Restore into an isolated environment, replay deletions through the account cleanup rules, invalidate restored sessions, check affected identities and private data, then admit traffic. Expire journal entries after all affected backups expire and restoration verification finishes. The provider and journal mechanism remain launch decisions.

Before launch configure the actual operator, monitored mailbox, notice details (including jurisdiction-specific rights, legal basis and recipients/transfers as applicable), and test email delivery, deletion recovery and provider retention. Guidance for reviewing the notice and retention periods: [ICO privacy information](https://ico.org.uk/for-organisations/uk-gdpr-guidance-and-resources/individual-rights/the-right-to-be-informed/what-privacy-information-should-we-provide/) and [storage limitation](https://ico.org.uk/for-organisations/uk-gdpr-guidance-and-resources/data-protection-principles/a-guide-to-the-data-protection-principles/storage-limitation/).

## Verification

Verify public contact with configured and missing settings, public navigation and restricted account access, graceful API failure, and SQL cleanup preserving active records. Verify the actual contact, notice approval and retention controls in staging.

Browser acceptance: [public support and privacy](../src/Tests/Joelitaire.E2E/features/web-app.feature).

Verified on December 21, 2026: the backend suite passed 120 tests without skips with 96.47% aggregate line coverage, including configured contact and SQL cleanup. The frontend suite passed 117 tests with 95.65% line coverage and its production build succeeded. The 22 regular desktop and mobile browser scenarios passed across the complete run and targeted rerun after fixing sign-in form persistence during session refresh.
