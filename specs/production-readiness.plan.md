# Production readiness

**Status — Deferred.** This backlog records the work to revisit before a public launch. The proposed first release is Single Player on a staging deployment, followed by a limited public rollout.

## Before opening registration

- [ ] **Staging and automated deployment.** Publish the web app and API under one HTTPS origin. Run DbMigrator before admitting traffic, with separate migration and runtime credentials. Add build, test, and coverage gates, a staging smoke test, and a tested rollback and migration recovery procedure. [Deployment instructions](../README.md#production-deployment) · [Database migrations](database-migrations.spec.md)
- [ ] **Account recovery and support.** Add email-based password reset with expiring, single-use links and invalidate existing sessions on reset. Verify confirmation, resend, password reset, and configured Google sign-in on the staging origin. Publish a support contact and provide a way for players to request account deletion. [Player accounts](accounts.spec.md)
- [ ] **Backups, alerts, and recovery.** Restore a SQL Server backup into a fresh environment and verify accounts, saved boards, and history. Connect existing telemetry to production dashboards and alerts for API errors, database readiness, and failed background jobs. [API observability](observability.spec.md)
- [ ] **Mobile and accessibility.** Verify home-screen installation in Safari on iOS and Chrome on Android as described in the [web app spec](web-app.spec.md). Play full games on iOS Safari and Android Chrome. Verify keyboard-only play, visible focus, screen-reader feedback for selections, invalid moves and results, and the existing select-card-then-destination interaction on touch. [Technical guidelines](technical.spec.md)

When this work resumes, start with the staging deployment pipeline, then implement password reset. Use staging to verify email delivery, database recovery, and the release process before opening registration.

## Rollout after Single Player

- [ ] **Bot Exhibition.** Enable it after Single Player and verify the race and resume paths in staging. [Bot Exhibition preview](multiplayer-modes.spec.md#bot-exhibition-gameplay-preview)
- [ ] **Daily and Weekly Solo.** Preview and release them independently after verifying UTC resets, attempt accounting, and recovery in staging. [Solo ladder release checks](single-player-ladder.spec.md#preview-and-release)
- [ ] **Player Exhibition and Ranked Race.** Verify concurrent play through the production proxy, rehearse an API restart during active races, and establish a support process for disputed or voided results. Start with one API instance for human races and establish one ordering authority per match before scaling across replicas. Existing browser scenarios cover reconnects before and after grace and retrying after a lost acknowledgment. [Player Exhibition release requirements](multiplayer-modes.spec.md#exhibition-release-requirements) · [Ranked Race release checks](ranked-race.spec.md#preview-and-release)

