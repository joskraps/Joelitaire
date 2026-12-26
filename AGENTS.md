# Joelitaire agent guidance

Joelitaire uses spec-driven development (SDD). Keep expected behavior in `specs/*.spec.md` so implementation and verification can refer to the same decisions.

## Start here

- [First playable milestone](specs/first-playable.spec.md) defines solo Klondike, private two-player co-op, and playtest acceptance.
- [Player accounts](specs/accounts.spec.md) and [saved solo games](specs/solo-persistence.spec.md) describe sign-in, persistence, and profile results.
- [Single Player](specs/single-player.spec.md) describes draw settings, timers, and server-owned scores.
- [Signed-in home](specs/player-home.spec.md) describes mode selection and game history.
- [Shared game scoring](specs/scoring.spec.md) defines completion precedence for all scored game modes.
- [Ranked Race](specs/ranked-race.spec.md) defines the approved weekly competitive mode. The [Single Player ladders proposal](specs/single-player-ladder.spec.md) tracks the daily and weekly solo formats.
- [Later multiplayer modes](specs/multiplayer-modes.spec.md) records the shared-board competition and same-deal race, including decisions still open.
- [Foundation expansion](specs/foundations.spec.md) defines infrastructure and game mode flag behavior.
- [SQL Server migrations](specs/database-migrations.spec.md) describes the centralized migration assembly and the DbMigrator workflow.
- [Technical guidelines](specs/technical.spec.md) captures the stack and server authority. [rules.txt](rules.txt) preserves the original project guidelines.

## Task guidance

Read the row that matches the change after identifying the owning spec. Load supporting files when the work needs them.

| Task | Start with | Supporting guidance |
|---|---|---|
| Ship a feature across the API and browser | [Add a full slice](.agents/skills/add-full-slice/SKILL.md) | [Vertical slice architecture](.agents/skills/vertical-slice-architecture/SKILL.md) for UI work, [Architecture](.agents/rules/architecture.md), [API and account boundaries](.agents/rules/api-security.md) |
| Add, change, or review a .NET API feature | [Add a backend feature](.agents/skills/add-feature/SKILL.md) | [API conventions](.agents/rules/api-conventions.md), [Architecture guard](.agents/workflows/architecture-guard.md) |
| Implement a dispatched command or query | [Mediator reference](.agents/skills/mediator-reference/SKILL.md) | [API conventions](.agents/rules/api-conventions.md) |
| Implement an EF Core read or paginated query | [Query patterns](.agents/skills/query-patterns/SKILL.md) | [Database rules](.agents/rules/database.md) |
| Add a backend module | [Add a module](.agents/skills/add-module/SKILL.md) | [Architecture guard](.agents/workflows/architecture-guard.md) |
| Change persisted data or an EF model | [Create a migration](.agents/skills/create-migration/SKILL.md) | [Database rules](.agents/rules/database.md), [migration helper](.agents/workflows/migration-helper.md) |
| Develop, refactor, or review a React UI feature | [Vertical slice architecture](.agents/skills/vertical-slice-architecture/SKILL.md) | [React Dev](.agents/skills/react-dev/SKILL.md), [Add a React page](.agents/skills/add-react-page/SKILL.md), [Frontend design rules](.agents/rules/frontend-design.md), [testing guide](.agents/skills/testing-guide/SKILL.md) |
| Add, update, style, debug, or compose shadcn components, or work with a shadcn registry or preset | [shadcn](.agents/skills/shadcn/SKILL.md) | [Frontend design rules](.agents/rules/frontend-design.md), [vertical slice architecture](.agents/skills/vertical-slice-architecture/SKILL.md), [React page skill](.agents/skills/add-react-page/SKILL.md) |
| Change live updates, multiplayer actions or reconnect behavior | [Realtime rules](.agents/rules/realtime.md) | [API and account boundaries](.agents/rules/api-security.md), [multiplayer spec](specs/multiplayer-modes.spec.md) |
| Verify a change or review code | [Testing guide](.agents/skills/testing-guide/SKILL.md) | [Testing rules](.agents/rules/testing.md), [code review](.agents/workflows/code-reviewer.md) |

For shadcn work, check [the existing primitives](src/web/src/components/ui/) and [components.json](src/web/components.json) first. Run shadcn CLI commands from `src/web` using the project's npm runner. Preview changes to installed components before updating them, and preserve Joelitaire's tokens and gameplay control behavior.

## Git workflow

- Start every feature, fix, test, and documentation change on a dedicated feature branch. Fetch `origin` and branch from `origin/main` with `git switch --no-track -c codex/<topic> origin/main` before editing. Reuse the feature branch for follow-up changes to the same task.
- Commit and push changes on the feature branch. Merge into `main` through a GitHub pull request. Never commit on local `main` or push directly to `origin/main`.
- Follow the [repository workflow in the README](README.md#git-workflow) for branch commands and GitHub branch protection.

## Workflow

1. Read the relevant specs and inspect the current implementation before changing code.
2. For a requested behavior change, update or add a spec before implementation. Describe the observable behavior, relevant edge cases, and how to verify it. A fix that restores documented behavior can use the existing spec.
3. Implement the smallest change that satisfies the spec. Keep future modes and unresolved rules outside the current milestone unless the user brings them into scope. If an unresolved decision materially changes the requested behavior, surface it before implementing the affected part.
4. Verify the change against the spec through the normal application entry points. For feature additions and changes, run only the relevant tests locally, including affected callers and acceptance scenarios. Add targeted tests when existing checks would miss a specific regression. Report any acceptance criteria you could not verify. GitHub Actions runs the full suite on push and on pull requests targeting main. The Full test suite check must pass before merging into main. [Continuous integration spec](specs/continuous-integration.spec.md)
5. Keep documentation and implementation aligned. If a spec changes during implementation, record the decision in the relevant spec and verify the final behavior against it.
6. Update `README.md` in the same change when shipped features, technologies, prerequisites, startup or test commands, local services or URLs, configuration keys or defaults, or deployment steps change. Verify the affected instructions against the implementation. Keep setup and configuration in the README and link to the owning spec for detailed behavior.

## Backend testing

- Update backend tests with each backend behavior change. Use focused unit tests for rules and boundary conditions, and HTTP plus real SQL Server integration tests for authorization, persistence, migrations, or concurrency.
- Require 95% aggregate backend line coverage. Run `pwsh -File scripts/test-backend-coverage.ps1` with `JOELITAIRE_SQL_TEST_CONNECTION` set to a SQL Server that permits disposable databases. A run with skipped tests or incomplete reports cannot satisfy the gate.
- Review uncovered lines and branch results when changing behavior. Keep coverage scoped to handwritten product code, including workers and host code. Keep tooling or scope changes independent of attempts to reach the threshold. Update shared test fixtures and coverage commands with the code they exercise.

## UI testing

- When implementing or changing UI behavior covered by a spec, add or update automated UI unit tests in the same change. Cover the affected acceptance criteria and relevant edge cases through observable rendering and interactions.
- Run the affected UI unit tests before marking the spec implemented. Stub API responses at the test boundary so UI unit tests run independently of the live backend.
- Require 95% aggregate frontend line coverage across handwritten application code. Run `npm.cmd --prefix src/web run test:coverage` and review uncovered behavior in the HTML report.
- Keep core browser journeys in the dedicated [Playwright and Gherkin project](src/Tests/Joelitaire.E2E/). Link each `.feature` file from its owning spec and keep steps focused on player actions and visible outcomes.
- Run `npm.cmd --prefix src/Tests/Joelitaire.E2E test` against the isolated Aspire `e2e` profile when changing an existing browser journey. See the [README](README.md#browser-end-to-end-tests) for setup.

## Feature organization

- Use vertical slices in the frontend and backend. Put backend feature routes, rules, and data access in their project under `src/Modules/`. The Gameplay module owns Klondike rules. Use `src/Foundations/` for cross-cutting infrastructure and `src/Host/` for the API and Aspire composition roots. Put UI components, API endpoints, and tests together in the matching frontend feature folder under `src/web/src/features/`.
- Apply the vertical slice architecture skill to UI feature development. Under `src/web/src/features/`, group distinct user operations under their feature domain and expose a single public React entry point per routed slice. Keep its UI, hooks, API contracts, validation, and tests close to that entry point. Use React Router in the app composition root for route wiring and RTK Query for endpoint registration. Test through the React entry point with stubbed API responses.
- Give standalone contracts, handlers, validators, and infrastructure types their own files under the relevant concern or feature.
- Keep shared infrastructure in the application setup. Reuse shared game rules where multiple modes need them.

## Project constraints

- The server owns game state and validates actions, turns, and results. Share the Klondike rules across modes and keep hidden card identities and unrevealed stock order off the client.
- Keep profile results separate by mode and apply the outcome rules in the relevant spec.
- Use the stack and independent implementation guidance in the technical spec. See the accounts spec for Google sign-in and account linking.
