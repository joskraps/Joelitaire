# Single Player ladders

Status: solo formats and deal assignment confirmed. Both ladders use the universal completion scoring rule. Daily and weekly attempt limits are confirmed. Ranking tiebreaks and UTC resets are confirmed.

Each ranked solo run is played independently on a server-verified solvable board. The first-season configuration is Draw One with a 10-minute server countdown. Keep daily and weekly solo standings separate from each other and from the human-versus-human [Ranked Race ladder](ranked-race.spec.md). Regular Single Player deals keep their existing options and history.

Allow one active ranked solo run per account across Daily and Weekly. A second tab or entry from the other ladder offers to resume the active run or concede it before starting another. Concurrent start requests must not create a second active run or consume an extra attempt. Regular Single Player has its own saved deal and is independent of this limit.

Persist the assigned deal when a run is requested and the deadline on the first accepted card move or stock action. Idle boards show the full 10 minutes and can be resumed or conceded. Period and attempt assignment use the original deal request. Use server-owned state, expected board versions, and durable command receipts. The original 10-minute server deadline runs through disconnects, closed tabs, and restarts. The player can resume the persisted board before that deadline. After the deadline, record a timeout and count the attempt. The deadline is the ranked solo reconnect limit. Keep the deal order and proof of solvability private. Void runs the server cannot settle reliably. Show the signed-in player's ranked solo results in Game History and make current and completed standings available.

## Weekly ladder

The [Weekly Solo browser scenario](../src/Tests/Joelitaire.E2E/features/weekly-solo.feature) covers the five-attempt limit and verifies that the ladder keeps the higher of two different scores.

- The server randomly selects a verified-solvable deal for each ranked run. Different players can receive different boards.
- Allow five ranked attempts per account per week. Starting a run consumes an attempt in its start week. Reconnecting resumes the same run. Concession and timeout consume the attempt. Only a server-voided run restores an attempt.
- Count only the account's highest final score from its non-void attempts for that week. Sort by final score descending. Equal scores share rank.
- Reset every Monday at 00:00 UTC. A run counts toward the week in which it started.
- Use the [shared completion scoring rule](scoring.spec.md#completion-precedence) and persist the final score with the run.

## Daily ladder

The [Daily Solo browser scenario](../src/Tests/Joelitaire.E2E/features/daily-solo.feature) compares the visible deal across two accounts and verifies the one-attempt limit and personal history.

- The server assigns one verified-solvable deal to the day. Every entrant for that day starts with the same board.
- Allow one ranked attempt per account per daily board. Starting the run consumes the attempt. Reconnecting resumes that run. Concession and timeout consume the attempt. Only a server-voided run makes the attempt available again. Show the remaining count as **1 attempt remaining** or **0 attempts remaining**. Disable **Start ranked run** when no attempt remains.
- Sort non-void runs by final score descending. For tied completed runs, rank the fastest server-recorded elapsed completion time first. Equal completion times share rank. Tied unfinished runs share rank.
- Reset every day at 00:00 UTC. Assign each run and its attempt to the UTC day it started. A run that crosses midnight keeps its assigned board and original 10-minute deadline. Display the next reset in the player's local time. A server void restores the attempt only for its original day.

## Preview and release

Deleting an account removes its Daily and Weekly results and ladder entries from all periods. Recalculate ranks for the remaining players. See [account deletion](accounts.spec.md#account-deletion).

- Give Daily and Weekly separate feature flags, both off by default. Enforce each flag on the server so either ladder can be previewed and released independently. Home uses server-reported availability. Account-scoped history remains readable when a ladder is unavailable.
- Before releasing either ladder, verify attempt limits across tabs, the shared active-run limit, UTC reset attribution, resume and void handling, and ranking order. For Daily, verify that every eligible player gets the same board for the same UTC day. For Weekly, verify independent deal selection and that only the best score contributes.
## Weekly Solo implementation

Weekly Solo uses the existing Solo board, expiry worker, and command receipts through its own feature-gated routes. Persist the UTC Monday for each attempt when play starts. Show the current week's remaining attempts, the next reset in local time, and a resume link while a run is active. Standings can be browsed by week and show the signed-in player's best score and rank. Weekly results have their own Game History view. Enable local preview with GameModes__WeeklySolo=true.

The Daily Solo implementation uses the same ranked Solo lifecycle as Weekly. Daily persists one server-selected verified deal per UTC date. Daily standings and history remain separate. Enable local preview with GameModes__DailySolo=true.

Standings appear in a centered card aligned with the ranked setup or matchmaking card. Period navigation uses equal-width previous and next controls and a centered UTC period label that wraps above the controls on narrow screens. Highlight the signed-in player, keep the table and numeric results readable, and show a centered empty state. Page controls show the current page and appear only when a next or previous page is available. Preserve period selection, rank order, pagination and retry behavior. Follow [DESIGN.md](../DESIGN.md#page-hierarchy-and-navigation).
