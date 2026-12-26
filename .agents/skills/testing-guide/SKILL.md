---
name: testing-guide
description: Verify Joelitaire spec changes with the existing .NET build, mocked Vitest UI tests and local Aspire smoke checks.
---

# Verify a spec change

Read the [testing rules](../../rules/testing.md). From the repository root, use the commands relevant to the change.

```powershell
dotnet test "<affected-test-project>" --filter "<filter>"
npm.cmd --prefix src/web test -- "<affected-test-file>"
npm.cmd --prefix src/Tests/Joelitaire.E2E test -- "<affected-scenario-filter>"
```

GitHub Actions runs the full suites and coverage gates. The frontend and backend each require 95% aggregate line coverage. See the [continuous integration spec](../../../specs/continuous-integration.spec.md).
For a live check, use [local HTTPS setup](../../../specs/local-https.spec.md) and run `dotnet run --project src/Host/Joelitaire.AppHost`. Use separate signed-in accounts when verifying private rooms, profile isolation or per-player push projections. Exercise reconnects and restart recovery when those paths change. Start the dedicated [E2E profile](../../../README.md#browser-end-to-end-tests) for browser scenarios. The Gherkin files exercise the live API and SQL Server with separate browser contexts for players.
