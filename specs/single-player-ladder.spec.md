# Single Player ladders

Status: solo formats and deal assignment confirmed. Both ladders use the universal completion scoring rule. Daily and weekly attempt limits are confirmed. Ranking tiebreaks and UTC resets are confirmed.

Each ranked solo run is played independently on a server-verified solvable board. The first-season configuration is Draw One with a 10-minute server countdown. Keep daily and weekly solo standings separate from each other and from the human-versus-human [Ranked Race ladder](ranked-race.spec.md). Regular Single Player deals keep their existing options and history.

Allow one active ranked solo run per account across Daily and Weekly. A second tab or entry from the other ladder offers to resume the active run or concede it before starting another. Concurrent start requests must not create a second active run or consume an extra attempt. Regular Single Player has its own saved deal and is independent of this limit.

Selecting **Start ranked run** consumes the attempt and starts the server's 10-minute clock in the same transaction that assigns the deal. No cards are visible before that transaction commits. The setup screen explains that the timer starts on entry. Retrying a start or opening another tab resumes the same unexpired run and deadline. Ranked runs already active at rollout keep their existing timing, and unranked practice keeps its first-action timer. Period and attempt assignment use the original deal request. Use server-owned state, expected board versions, and durable command receipts. The deadline runs through disconnects, closed tabs, and restarts. After the deadline, record a timeout and count the attempt. Keep the deal order and proof of solvability private. Void runs the server cannot settle reliably. Show the signed-in player's ranked solo results in Game History and make current and completed standings available.

## Weekly ladder

The [Weekly Solo browser scenario](../src/Tests/Joelitaire.E2E/features/weekly-solo.feature) covers the five-attempt limit and verifies that the ladder keeps the higher of two different scores.

- The server persists five distinct verified-solvable deals per UTC week in attempt order. Every player receives the same deal for a given attempt number. A server void restores the same attempt number and deal. A week with attempts assigned under the original random-deal rules finishes under those rules. Start the shared schedule in the first week with no legacy assignments.
- Allow five ranked attempts per account per week. Starting a run consumes an attempt in its start week. Reconnecting resumes the same run. Concession and timeout consume the attempt. Only a server-voided run restores an attempt.
- Count only the account's highest final score from its non-void attempts for that week. Sort by final score descending. Equal scores share rank.
- Reset every Monday at 00:00 UTC. A run counts toward the week in which it started.
- Use the [shared completion scoring rule](scoring.spec.md#completion-precedence) and persist the final score with the run.

## Daily ladder

The [Daily Solo browser scenario](../src/Tests/Joelitaire.E2E/features/daily-solo.feature) compares the visible deal across two accounts and verifies the three-attempt limit, identical retries, practice and personal history.

- The server assigns one verified-solvable deal to the day. Every entrant for that day starts with the same board.
- Allow three ranked attempts per account per daily board. Each starts the same board with a fresh 10-minute countdown. Starting the run reserves its ordinal (1, 2 or 3); resuming preserves it. Concession and timeout consume it, and a server void restores it. A successful solve locks the ranked result for that UTC day. Show remaining attempts out of three, the next attempt score percentage, and a completed or exhausted state. Disable ranked starts once solved or exhausted.
- After solving or exhausting ranked attempts, offer unlimited unranked practice on today's same board. Practice is independent of ranked attempts, standings, ranked and regular history, and achievements. Resume an active practice board for the current day; practice never unlocks ranked attempts.
- For a completed run, multiply the shared final score by 100%, 85%, or 70% for attempts 1, 2, or 3 respectively. Round down to whole points and preserve completion precedence with a minimum completed score of 1,000; unfinished scores retain the shared bounds. Persist the adjusted score and return it consistently on reads and retries. Keep the best scored non-void result per account per day. Rank by score descending, then fastest server-recorded elapsed completion time for tied solves. Equal completion times and tied unfinished scores share rank. Show the solve attempt in standings and the attempt number in ranked history. Existing ranked runs use attempt one; historical scores and receipts remain valid.
- Reset every day at 00:00 UTC. Assign each run and its attempt to the UTC day it started. A run that crosses midnight keeps its assigned board and original 10-minute deadline. Display the next reset in the player's local time. A server void restores the attempt only for its original day.

## Preview and release

Deleting an account removes its Daily and Weekly results and ladder entries from all periods. Recalculate ranks for the remaining players. See [account deletion](accounts.spec.md#account-deletion).

- Give Daily and Weekly separate feature flags, both off by default. Enforce each flag on the server so either ladder can be previewed and released independently. Home uses server-reported availability. Account-scoped history remains readable when a ladder is unavailable.
- Before releasing either ladder, verify attempt limits across tabs, the active-run limit, UTC reset attribution, immediate deadlines, resume and void handling, and ranking order. For Daily, verify that every eligible player gets the same board for the same UTC day. For Weekly, compare the first two attempts across two accounts and verify that only the best score contributes.
## Weekly Solo implementation

Weekly Solo uses the existing Solo board, expiry worker, and command receipts through its own feature-gated routes. Persist the UTC Monday for each attempt when play starts. Show the current week's remaining attempts, the next reset in local time, and a resume link while a run is active. Standings can be browsed by week and show the signed-in player's best score and rank. Weekly results have their own Game History view. Enable local preview with GameModes__WeeklySolo=true.

The Daily Solo implementation uses the same ranked Solo lifecycle as Weekly. Daily persists one server-selected verified deal per UTC date. Daily standings and history remain separate. Enable local preview with GameModes__DailySolo=true.

Standings appear in a centered card aligned with the ranked setup or matchmaking card. Period navigation uses equal-width previous and next controls and a centered UTC period label that wraps above the controls on narrow screens. Highlight the signed-in player, keep the table and numeric results readable, and show a centered empty state. Page controls show the current page and appear only when a next or previous page is available. Preserve period selection, rank order, pagination and retry behavior. Follow [DESIGN.md](../DESIGN.md#page-hierarchy-and-navigation).
