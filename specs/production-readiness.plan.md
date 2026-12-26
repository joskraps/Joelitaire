# Production readiness

**Status — In progress.** This backlog records the work to revisit before a public launch. The proposed first release is Single Player on a staging deployment, followed by a limited public rollout.

## Deployment foundation

- [x] Define Docker builds for the web, API, and DbMigrator and a provider-independent Helm chart.
- [x] Build all three images locally, lint and render the chart, and smoke-test the packaged entry points. [Production deployment spec](production-deployment.spec.md)
- [ ] Publish the release images manually to the selected registry.
- [ ] Select a Kubernetes environment, image registry, domain, TLS ingress, external SQL Server, Redis, persistent key storage and SMTP service. Keep provider-specific configuration outside the chart.
- [ ] Run the build, coverage and image scan gates manually. Deploy to staging for release acceptance.
- [ ] Verify ingress streaming, migration failure, pod restart, backup restore and rollback on staging.

Deployment automation is deferred by decision. GitHub Actions runs the [merge test gate](continuous-integration.spec.md). Production-provider selection, staging and release verification, backups, operational monitoring and alerts, disaster recovery, and physical-device mobile/accessibility verification are deferred until the provider is selected. Continue feature implementation and local automated verification independently. Keep deployment artifacts in the repository-root `deploy/` directory, organized by deployment tool. Use the Docker builds from `deploy/docker/` and the provider-independent chart from `deploy/helm/` for manual deployment when the provider and registry are selected.

## Before opening registration

- [x] **Account support and privacy surfaces.** Publish public support and privacy pages, configurable contact, and the retention policy. [Account support and retention](account-support.spec.md)
- [ ] **Public policy approval and account protection.** Configure and verify the operator and mailbox, approve the notice, enforce provider retention and review registration, invitation and matchmaking abuse controls.
- [ ] **Staging and manual deployment.** Publish the web app and API under one HTTPS origin. Run DbMigrator before admitting traffic, with separate migration and runtime credentials. Run the existing build, test, and coverage gates manually, perform a staging smoke test, and rehearse rollback and migration recovery. [Deployment instructions](../README.md#production-deployment) · [Database migrations](database-migrations.spec.md)
- [x] **Password recovery.** Implement email-based password reset with expiring, single-use links and existing-session invalidation. Verify through browser-component tests, the SQL Server HTTP integration suite, and the Mailpit browser scenario. [Player accounts](accounts.spec.md#password-recovery)
- [x] **Account deletion.** Permanent self-service deletion, identity and private-data cleanup, session invalidation, and anonymized shared results are implemented and verified with the SQL Server, browser-component, and live browser suites. [Player accounts](accounts.spec.md#account-deletion)
- [ ] **Account support and staging verification.** Verify confirmation, resend, password reset, and configured provider sign-in on the staging origin using the selected email service. Verify the configured support mailbox and rehearse the independent deletion journal and backup recovery procedure. [Player accounts](accounts.spec.md)
- [ ] **Backups, alerts, and recovery.** Restore a SQL Server backup into a fresh environment and verify accounts, saved boards, and history. Connect existing telemetry to production dashboards and alerts for API errors, database readiness, and failed background jobs. [API observability](observability.spec.md)
- [ ] **Mobile and accessibility.** Verify home-screen installation in Safari on iOS and Chrome on Android as described in the [web app spec](web-app.spec.md). Play full games on iOS Safari and Android Chrome. Verify keyboard-only play, visible focus, screen-reader feedback for selections, invalid moves and results, and the existing select-card-then-destination interaction on touch. [Technical guidelines](technical.spec.md)

The account-facing features, policy and abuse controls are in place. Operational retention, staging and release verification remain deferred until the production provider is selected.

- [x] **Registration, invitation and matchmaking abuse protection.** Server-side rate limits, persisted invitation quotas and ready-check cooldown are implemented. [Abuse protection](abuse-protection.spec.md)
- [ ] Verify trusted proxy client addresses, provider edge abuse protection and operational alerting in staging.

## Rollout after Single Player

- [ ] **Bot Exhibition.** Enable it after Single Player and verify the race and resume paths in staging. [Bot Exhibition preview](multiplayer-modes.spec.md#bot-exhibition-gameplay-preview)
- [ ] **Daily and Weekly Solo.** Preview and release them independently after verifying UTC resets, attempt accounting, and recovery in staging. [Solo ladder release checks](single-player-ladder.spec.md#preview-and-release)
- [ ] **Player Exhibition and Ranked Race.** Verify concurrent play through the production proxy, rehearse an API restart during active races, and establish a support process for disputed or voided results. Start with one API instance for human races and establish one ordering authority per match before scaling across replicas. Existing browser scenarios cover reconnects before and after grace and retrying after a lost acknowledgment. [Player Exhibition release requirements](multiplayer-modes.spec.md#exhibition-release-requirements) · [Ranked Race release checks](ranked-race.spec.md#preview-and-release)
- [ ] **Private Co-op and Shared-board Competition.** Verify shared turns, reconnect, simultaneous room actions, scoring, results and badges; release independently after staging acceptance.
- [ ] **Friends and invitations.** Verify relationship authorization, presence, invitation expiry and acceptance, mode flags and abuse controls before enabling the associated multiplayer modes.
- [ ] **Solo Challenges and achievements.** Verify dated resets, award idempotency, history and settled placement medals in staging.
- [x] **Login with Amazon.** Implement sign-in, first-time registration and explicit linking alongside Google on an existing account. [Player accounts](accounts.spec.md#login-with-amazon)
- [x] **Sign in with Apple.** Configurable sign-in, registration, explicit account linking, identity token validation and account-deletion revocation are implemented and locally verified. Live credential, developer eligibility, registered domain and staging checks for both additional providers remain deferred until provider selection. [Player accounts](accounts.spec.md#sign-in-with-apple)
- [ ] **Multi-replica deployment.** Establish distributed realtime delivery, ordering ownership, coordinated workers, and deletion admission across replicas before increasing API replicas.

## Deferred application enhancements

These features are deferred by decision and are outside the current feature-complete scope. Revisit them when requested.

- [ ] **Joelitaire email change.** Define and implement a secure account-email change and recovery workflow. The assigned address remains immutable until that feature ships. [Player accounts](accounts.spec.md#email-and-confirmation)
- [ ] **In-application game dispute reporting and resolution.** Define a player-facing reporting process for disputed game outcomes and an authorized, audited resolution workflow. Until implemented, the existing support mailbox handles game disputes. [Account support](account-support.spec.md#support-and-restore-procedure)
