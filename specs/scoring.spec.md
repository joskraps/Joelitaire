# Shared game scoring

## Completion precedence

- In every game mode that scores a board or run, the server awards completion points exactly once when all four foundations are complete. The scoring formula must guarantee that the lowest possible completed-run score is strictly higher than the highest possible unfinished-run score under the same scoring rules and competitive configuration. An unfinished run includes a timeout, concession, or other terminal result without a completed board.
- Keep scoring and completion server-owned. Persist the final score and outcome together and keep both unchanged when a committed command is replayed. Apply the same scoring rules to human and bot runs where both compete under the same configuration.
- This rule applies to game scores, including ordinary Single Player, both Exhibition modes, Ranked Race, daily and weekly Solo ladders, and future scored game modes. Race results still resolve by first valid completion in server receipt order. Ranked Race ladder points remain 3 for a win, 1 for a draw, and 0 for a loss.

## Score formula

- Compute the raw score from the mode's card points, stock penalties, and any applicable time bonus. Keep the raw score and undo snapshots for game calculations. Apply the score bounds to the reported base score so reaching a bound does not change the effect of a later move or Undo.
- Bound the base score to −999 through +999 inclusive. Add 2,000 points once for a completed board. An unfinished run has a final score from −999 through +999. A completed run has a final score from 1,001 through 2,999.
- Verify both boundaries, an unfinished run at +999, a completed run with a base score of −999, and a retry of the final move. Confirm that the weakest possible completed run outscores the strongest possible unfinished run.
- In shared-board competition, both players receive the completion bonus because they share the same board. Apply the score bounds per player and compare their final scores when play settles. See the [competition scoring rules](shared-board-competition.spec.md).

- Daily Solo applies the [attempt multiplier](single-player-ladder.spec.md#daily-ladder) to completed final scores, with a 1,000-point minimum preserving completion precedence. Unfinished scores and other modes use the shared formula unchanged.

## Scoring cutover

- Clear stored score values for games and runs already finished at cutover. Keep the game and match records, outcomes, completion times, and elapsed-time rankings. History can still show those records with an unavailable score.
- Games already active at cutover finish under their original scoring rules, with their current score and undo state intact. Use the new formula for games started after cutover. Use the server-recorded start or persisted cutover membership to identify in-flight games.
- Keep one Top 10 score ranking per existing mode and configuration. Games with an unavailable score are omitted. Use no legacy label, scoring-version field, or separate score leaderboard. New solo ladders open using the shared completion formula.

## Implementation order

Implement shared scoring and the database cutover first, followed by Weekly Solo, Daily Solo, and Ranked Race. Apply the cutover migrations with the API stopped. Existing terminal scores are cleared from stored projections, snapshots, and retry receipts. Retry receipts continue to return the same result apart from cleared historical score values.
