# Ranked Race

Status: implemented as a default-off preview. Ranked Race is a human-versus-human Same-Deal Race with its own weekly ladder. Existing Exhibition results stay in Game History and do not contribute to this ladder.

The [Ranked Race browser scenario](../src/Tests/Joelitaire.E2E/features/ranked-race.feature) covers two-player matchmaking, reconnecting before and after grace expires, retrying a committed move after a lost acknowledgment, and a draw that settles once for each player.

## Matchmaking

- A signed-in player who meets Joelitaire's account requirements can enter the queue. An account can have one queue entry or one active Ranked match at a time. Duplicate tabs share that state. A player can leave the queue before being matched.
- Pair the next two eligible players in queue order. Accounts cannot match themselves. A pair can start up to three Ranked matches against each other per UTC day. Once the pair reaches the cap, skip that pairing until the next UTC day and continue looking for eligible opponents. Count the cap by the server-recorded match start. Void matches do not count.
- Offer both players a 30-second server-timed ready check. When both accept, commit the pairing. Each game screen acknowledges that it is loaded. The server schedules the three-second countdown only after both acknowledgments, and withholds both boards until that countdown ends. If a screen does not acknowledge within 30 seconds of pairing, void the match and exclude it from standings and the opponent cap. Duplicate acknowledgments preserve the original countdown. If one declines, place that player in a 60-second cooldown and return the other to their original queue position. If a ready check times out, place each non-accepting player in cooldown and return each accepting player to their original queue position. Cooldown blocks matching until expiry. [Abuse protection](abuse-protection.spec.md#limits) A canceled ready check creates no ladder result and does not count toward the opponent cap.
- The server persists queue, ready-check, and match state. Concurrent requests must not duplicate an entry, claim a player twice, bypass the opponent cap, or start a match twice.

## First-season configuration and outcomes

- Every match uses Draw One, a 10-minute timer, and one deal randomly selected from the server's verified-solvable Draw One pool. Both players start from that deal and play independent boards. At the scheduled reveal, the shared 10-minute timer starts even if neither player acts. Reject actions before reveal. Matches already paired at rollout retain their original timing. Keep hidden cards and the proof of solvability private.
- Reuse the [Player Exhibition rules](multiplayer-modes.spec.md#player-exhibition-rules). The first valid completion in server receipt order wins. If neither completes, compare both final game scores after both runs end. Equal scores draw. A concession freezes that player's run, and the opponent can continue until completion, concession, or the countdown deadline.
- Reuse authenticated HTTP POST for actions and SSE for live updates. Every move includes a command ID and expected board version. A retry of an accepted command returns the recorded result without applying the move again. Scope all snapshots, actions, and events to the authenticated participant.
- Reuse the 60-second reconnect grace after connection loss. Following an API restart, resume from the persisted board and original countdown deadline. If the server cannot recover a valid result, record the match as void, show it in each participant's Game History, and exclude it from the ladder and daily opponent cap.

## Weekly standings

- Game scores follow the [shared completion scoring rule](scoring.spec.md#completion-precedence).
- Award 3 ladder points for a win, 1 for a draw, and 0 for a loss. Record each finished ranked match exactly once. Store the result and ladder contribution atomically.
- Sort by ladder points, then total wins. Players still tied share the same rank and the next rank skips the tied places.
- Start a new ladder week every Monday at 00:00 UTC. A match contributes to the week in which it started, even when it finishes after reset. The prior week's standings become final once its remaining matches settle. Display the reset in the player's local time.
- Signed-in players can browse the current ladder and completed weeks. Show rank, display name with username fallback, points, wins, draws, and losses. Show the signed-in player's own standing even when it falls outside the visible page. Game History shows each player's own Ranked matches. Keep account IDs and email addresses private.
- [Account deletion](accounts.spec.md#account-deletion) removes the deleted player's queue entry, returns a ready-check opponent to their original position, and voids an active match. Completed shared results retain the remaining player's points and history. Exclude the anonymous deleted seat from standings, including settled weeks.

## Preview and release

- Gate Ranked Race with a separate server-enforced RankedRace flag, off by default. Begin with a private local or staging preview on a single API instance. A multi-instance deployment needs one ordering authority per match before enabling Ranked there.
- Before the first public week, verify simultaneous joins and ready checks, timeout and queue-position recovery, the UTC rematch cap, deal equality and board privacy, reconnect and lost-acknowledgment retries, and exactly-once ladder settlement across Monday reset. Verify shared ranks, voids, completed weeks, and account-scoped history.

## Implementation

Use a durable FIFO queue and server-timed ready offers. Match play reuses the Player Race engine and command receipts through Ranked-only API routes. The persisted final room outcome is the single source for ladder points, with standings assigned by the scheduled start. Enable local preview with GameModes__RankedRace=true.

## Release verification

### Automated Ranked Race verification

On December 11, 2026, the automated scenario passed in two isolated Chromium sessions against the disposable Aspire profile at `https://localhost:5175`, using the real server timers. Playwright dropped an HTTP 200 response after the second draw committed. **Retry move** sent the same command ID, payload, and expected version. The saved board stayed at version 2 with 22 stock cards and the same score. After the server showed the player as reconnecting, returning within grace restored the same board and original countdown. After a second disconnect outlasted grace, the returning player saw the concession with draw and undo disabled. The concession advanced the version once and kept the cards and score frozen. The other player could still draw, then conceded at the same score. Both sessions showed a points draw, exactly one ladder point per player, and one draw in each player's Game History.

### Additional release checks

- December 11, 2026, local Aspire through the HTTPS proxy, with separate accounts in Chrome and Edge. SQL Server reported the Ranked Race migration applied. Both players received the same ready offer. One acceptance left the match pending. The offer expired after 30 seconds, requeued the accepting player, and removed the other player. A fresh offer started the race after both accepted.
- Both players received the same Draw One deal and 10-minute deadline. Drawing stock in one browser left the other board unchanged. Both players conceded with equal scores. Each received one ladder point, shared rank, and had exactly one result in their own Game History.
- The preview exposed a stale queue response that could reopen a finished match from **New race**. A UI regression test and a second live race verified that both players could return to the ladder after settlement.
- A second local Chrome and Edge run submitted concurrent joins and ready acceptances. Both browsers opened the same match. A third signed-in account received 404 for that match's board and action routes and had no entry for it in personal Game History.
- The browser test dropped the first draw's HTTP 200 response after the server accepted it. Chrome lost contact, reconnected within grace, and used **Retry move**. The payload, command ID, and expected version matched the original request. Chrome's persisted board stayed at version 1 with 23 stock cards, Edge still had 24, and the start and deadline remained unchanged.
- Navigating away long enough to enter reconnecting status and returning within 60 seconds restored the board and clock. After a later absence past grace expiry, the returning player was conceded and could no longer draw. The opponent could still act. Both browsers received the same points draw, with one history entry and one ladder point per player.
- The SQL-backed Race suite passed all 13 tests. A controlled clock verified queue-position recovery, decline, the three-match UTC cap and reset, and receipt replay during settlement across the Monday reset. A fresh match-store instance recovered the committed draw, board version, original deadline, and command receipt from SQL. The recovery worker voided a corrupt snapshot in a separate test database, excluded the result from standings, recorded it in both participants' histories, and finalized the previous week after the void.
- During an active match, Aspire restarted the API resource. The unconfigured development API rotated its JWT signing key, so both players signed in again. The match recovered with the same saved board and deadline. Replaying the persisted command left the stock at 23 and the board at version 1. A new command with the stale version returned 409, and reusing the original ID with a different action returned 400. The board response hid face-down cards and unrevealed stock order and exposed only the opponent's score, foundation count, and status.

Standings appear in a centered card aligned with the ranked setup or matchmaking card. Period navigation uses equal-width previous and next controls and a centered UTC period label that wraps above the controls on narrow screens. Highlight the signed-in player, keep the table and numeric results readable, and show a centered empty state. Page controls show the current page and appear only when a next or previous page is available. Preserve period selection, rank order, pagination and retry behavior. Follow [DESIGN.md](../DESIGN.md#page-hierarchy-and-navigation).
