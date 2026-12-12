# Same-Deal Race implementation plan

The [multiplayer spec](multiplayer-modes.spec.md#same-deal-race) defines the player-facing rules. Develop and playtest under the SameDealRace flag. Private co-op, shared-board competition, and ranked play are separate work.

## Current preview

- Player Exhibition has authenticated private rooms, settings, readiness, independent runs from the same deal, and SQL Server persistence. Bot Exhibition supports the same draw, timer, and deal settings with a selectable bot difficulty.
- Both formats submit actions by authenticated HTTP POST with a command ID and an expected board version. SSE carries live updates. Reconnecting refreshes the saved snapshot. Player Exhibition also reports presence when the event stream connects and sends periodic heartbeats. A single API instance orders admitted Player Exhibition operations within each room.
- Game History shows race outcomes, scores, and run status. Bot and Player Exhibition each show the fastest 10 completed player runs per configuration. Single Player has its own top 10 score rankings.
- Enable the preview locally through Aspire with GameModes:SameDealRace enabled.

## Before release

1. Verify durable command receipts for both Exhibition formats against SQL Server. Replays return the committed result, and reuse of an ID with a different payload is rejected.
2. Run a local two-session Aspire playtest through the HTTPS proxy. Interrupt and reconnect the event stream before and after the reconnect deadline. Verify presence, the saved board and clock, current opponent progress, terminal results, and that neither player receives the other player's private cards.
3. Drop an action acknowledgment after the server commits the action. Retry with the same command ID and expected version. Check that the original result is recognized and board, score, and terminal result change once. Submit a new command with a stale version and verify rejection.
4. Verify membership and simultaneous joins, mode flag enforcement, shared starting deals, and independent boards and undo. Verify same-millisecond finishes, invalid earlier requests, deadline handling, completion outranking concession, and tied scores with a controlled clock where practical.
5. Verify history isolation and fastest-time grouping by draw setting, time mode, applicable duration, and deal setting, plus difficulty for Bot Exhibition. Run the builds, backend tests, and UI tests. Automated browser E2E remains deferred.

If deployment requires multiple API instances, establish one ordering authority for each room before enabling Player Exhibition on that deployment.

## Verification on 2026-12-10

- Live Bot and Player Exhibition on Aspire recovered the saved board after reopening SSE. The test client discarded the first move response body and retried the same command ID and expected version. In both modes the stock dropped from 24 to 23 once and the acting board remained at version 1. In the two-session race the other board stayed at version 0, and a new command with a stale version returned HTTP 409.
- In a live Player Exhibition race, the opponent showed reconnecting after the 15-second contact threshold. The host reconnected inside the 60-second grace period and recovered the same board version and running clock. After a second disconnect and grace expiry, the host reconnected as conceded and could no longer play. The guest stayed active and later conceded. Equal scores produced a single points draw in the host's history, and the result stayed out of the third account's history.
- The live race kept boards hidden before the start and gave both players the same starting layout. Draw and Undo affected only the acting board. A third account could neither read the full room or match nor submit a move, and the result was absent from its history. Simultaneous seat claims on a separate room returned one HTTP 200 and one HTTP 409. The named HTTPS proxy also returned authenticated mode availability.
- Controlled backend checks cover same-time finish ordering, invalid earlier moves, completion outranking a higher-scoring concession, and the exact countdown deadline. SQL Server checks cover replaying terminal commands and the fastest 10 by configuration and account for both formats. The disabled-mode check exercises authenticated lobby and bot start routes on a separate local test host.
- All 11 backend tests, including the SQL Server cases, and all 58 UI tests passed. Both builds succeeded. The .NET build reported NU1903 for Microsoft.Bcl.Cryptography 10.0.2.
- The API smoke checks used authenticated sessions and SSE streams through the local Vite HTTPS endpoint.

### Two-browser verification through the named HTTPS proxy

Player Exhibition ran in separate Chrome and Edge profiles at https://joelitaire.localhost. Both players joined and readied through the browser UI.

- Lost acknowledgment passed. Chrome suppressed the HTTP 200 response to an accepted draw and displayed Retry move. Selecting Retry move sent the identical command ID, expected version, and payload. Chrome showed stock 23, SQL-backed state remained at board version 1, and Edge still showed stock 24.
- Reconnect before grace expiry passed. Edge displayed Opponent reconnecting during the disconnect and Opponent playing after Chrome returned. Chrome displayed the saved board, and the server start time stayed the same.
- Reconnect after grace expiry passed. Edge showed Opponent conceded. Chrome reopened the race and showed You conceded with Draw disabled. Edge could still play and chose Concede. Both browsers displayed Draw based on points.
