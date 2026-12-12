---
name: testing-guide
description: Verify Joelitaire spec changes with the existing .NET build, mocked Vitest UI tests and local Aspire smoke checks.
---

# Verify a spec change

Read the [testing rules](../../rules/testing.md). From the repository root, use the commands relevant to the change.

```powershell
dotnet build Joelitaire.slnx
pwsh -File scripts/test-backend-coverage.ps1
npm.cmd --prefix src/web run test:coverage
npm.cmd --prefix src/web run build
npm.cmd --prefix src/Tests/Joelitaire.E2E test
```

The frontend gate enforces 95% aggregate line coverage. Open `src/web/coverage/index.html` to review missed lines and branches.

For the backend gate, set `JOELITAIRE_SQL_TEST_CONNECTION` to a SQL Server connection that can create disposable databases. Use the merged report to review the 95% line requirement and inspect uncovered branches. For a live check, use [local HTTPS setup](../../../specs/local-https.spec.md) and run `dotnet run --project src/Host/Joelitaire.AppHost`. Use separate signed-in accounts when verifying private rooms, profile isolation or per-player push projections. Exercise reconnects and restart recovery when those paths change. Start the dedicated [E2E profile](../../../README.md#browser-end-to-end-tests) for browser scenarios. The Gherkin files exercise the live API and SQL Server with separate browser contexts for players.
