# Saved solo games and profile results

- Save each authenticated solo deal in SQL Server, including stock order, board version, and up to 100 undo snapshots. The same player can resume the deal after an API restart. A browser tab remembers the account's last deal.
- Store successful command receipts in the same commit as game changes and any completion event. The same command ID and payload return the original result, even after another move or a restart. A new command must match the current board version. Simultaneous submissions against the same version produce at most one committed change. Return HTTP 409 for a stale submission and let the UI refresh.
- Record the terminal outcome, completion time, and score with the final move, automatic finish, timeout, or confirmed concession. See the [Single Player spec](single-player.spec.md). Previously recorded outcomes without a completion time appear in history with an unavailable date. A completed game has one outcome. In-progress games do not affect profile totals.
- Show solo wins, losses, and win rate for the signed-in player. Win rate is wins divided by wins plus losses, and the UI shows a dash before the first completed game. Co-op results will have their own totals when co-op is implemented.
- Verify a saved board and undo after an API restart, conflicting moves, cross-account isolation, and a concession counted once. Cover profile presentation and failure recovery with UI unit tests.

Apply the [scoring cutover](scoring.spec.md#scoring-cutover) to stored scores. Preserve active deals and their undo state.
