# Later multiplayer modes

Single Player is implemented. Player Exhibition, Bot Exhibition, and Ranked Race are playable previews. Private co-op is a [playable preview](private-coop.spec.md). Shared-board competition is a [playable preview](shared-board-competition.spec.md). All modes share server-side Klondike rules and server-authoritative game state. Scored runs follow the [shared completion scoring rule](scoring.spec.md#completion-precedence).

Configuration and lobby entry pages use centered page titles and concise descriptions, a Back to Home link, consistent setup cards and full-width primary actions. Bot settings, player-room creation and joining, host room settings, and private co-op/shared-board room entry use aligned form labels and controls with visible selection, pending, validation and error states. Keep invite codes readable and wrapping on narrow screens. Preserve all existing setup choices, authorization, and gameplay behavior. The ladder and challenge preparation screens use the same heading and action patterns. See [DESIGN.md](../DESIGN.md#page-hierarchy-and-navigation).

## Shared-board competition

See the [shared-board competition specification](shared-board-competition.spec.md) for scoring, turns and outcomes.

## Same-Deal Race

### Race formats

- Player Exhibition is the private, unranked race between two signed-in players described below.
- Bot Exhibition is an unranked race between one signed-in player and a server-controlled bot playing the same deal on a separate board. The player selects bot difficulty before the start. The initial levels are Relaxed, Standard (default), and Quick.
- Ranked Race is a human-versus-human race with a weekly player ladder. The approved [Ranked Race spec](ranked-race.spec.md) defines matchmaking, the first-season configuration, the weekly ladder, and release checks. Exhibition results remain separate.

### Bot Exhibition opponent

- The bot receives only the information a player can see on its own board. It chooses moves without reading hidden card identities, unrevealed stock order, the player's board, or a stored solution.
- The initial strategy favors moves that expose a face-down card, then legal foundation moves and waste placements. If none apply, it draws or recycles. When it has exhausted the stock without playing a card since the last recycle or the start, it concedes instead of repeating an unchanged pass.
- The server applies the same move rules and scoring to both players. Bot actions go through the same race adjudication as human actions. Difficulty controls move cadence. Quick waits 2 seconds between actions, Standard waits 3 seconds, and Relaxed waits 4 seconds. All three use the same move strategy. Display the selected difficulty in setup and in completed Bot Exhibition results.

### Bot Exhibition gameplay preview

The [Bot Exhibition browser scenario](../src/Tests/Joelitaire.E2E/features/bot-exhibition.feature) covers Quick difficulty, live bot progress, and restoring a saved Draw Three board from Home.

The Development preview starts a Random or Guaranteed Solvable deal with Draw One or Draw Three and either Countdown or Elapsed Time. The server reveals the board after three seconds and starts both clocks and the bot's move schedule on the player's first accepted card move or stock action and sends only the player's visible board and the bot's public progress. Bot moves are scheduled server-side and push updates over the existing realtime event stream. The client refreshes its snapshot when the stream reconnects. Save the deal, both boards, undo state, bot cadence, absolute start and deadline, and results in SQL Server. The player can resume the active match after an API restart. Starting another match abandons the prior active match and leaves completed results intact. Game History lists finished matches, and the fastest 10 player completions are ranked separately by draw count, timer setting, and bot difficulty. Fastest-time groups also include the deal setting.

### Player Exhibition rules

The [Player Exhibition browser scenario](../src/Tests/Joelitaire.E2E/features/player-exhibition.feature) exercises a private invite, both ready actions, the shared opening deal, reconnecting before and after grace expires, and retrying a committed move after a lost acknowledgment.

Both exhibition formats support Random and Guaranteed Solvable. Keep separate server-only pools by draw setting and verify each stored solution against the live rules. The server persists both runs and the final result. The room link resumes an active run. A presence heartbeat every five seconds lets the server detect a lost connection after 15 seconds without contact, then apply the 60-second reconnect window. Both Exhibition formats use authenticated HTTP POST for actions and server-sent events (SSE) for live updates. Snapshot GET requests read committed state. Presence requests and the race worker advance lifecycle state. When the event stream connects or reconnects, the client sends presence immediately and refreshes the snapshot. The preview uses one API instance for receipt ordering. Room writes are serialized per room, and moves admitted to a room queue finish independently of the request connection. Before running multiple API instances, route all writes and scheduled updates for each room through a single ordering owner. Game History includes Player Exhibition results and fastest times. Ranked play remains separate.

- A host creates a private two-player room and shares an invite. The host selects Draw One or Draw Three, the time mode, and the deal setting before players ready up. Both players see the settings. A settings change clears both ready states.
- Show connection quality for both seats before players ready up, based on recent browser-to-server round-trip samples. Expire measurements after 15 seconds. Connection estimates are advisory and never affect result ordering. After both ready up, the server starts a shared three-second countdown. Reveal the boards only when the race starts. Both players receive separate copies of the same starting tableau and stock order and play independently.
- Random is the default deal setting. Guaranteed Solvable selects a deal with a verified solution under the chosen draw setting. The server chooses each deal independently, so repeats are possible. Keep the deal private before the start and keep the solution private.
- Countdown races use a shared server deadline and default to 10 minutes. The host can select 1–30 minutes. Elapsed Time races have no deadline. Both boards become playable when the three-second countdown ends. Both modes start the shared gameplay clock on the first accepted card move or stock action by either player. Show the full countdown duration or zero elapsed time until then. Rejected actions, concessions, and reconnects leave the clock idle. A player whose run ends before the first move records zero elapsed time. In Bot Exhibition, conceding before the first move ends the match at the current scores. Already running clocks keep their original start and deadline.
- Use Single Player card-move points, stock-recycle penalties, and Undo. Undo restores only the player's previous board and score. The clock continues running. Race scoring has no time bonus.
- Display when a move is awaiting acknowledgment. In Player Exhibition, the server records receipt time at queue admission before game-rule validation and orders admitted operations within each room, including arrivals in the same millisecond. Client timestamps and estimated network latency do not affect the result.
- Show the opponent's live score, foundation count out of 52, and status. Each player's board remains private.
- A disconnect starts a 60-second reconnect window. Both clocks continue and the opponent can keep playing. Reconnecting restores the server-saved board. If the window expires while the race is active, end that run as a concession.
- A concession freezes that player's score and elapsed time. The other player keeps playing until completion, concession, or the countdown deadline.
- [Account deletion](accounts.spec.md#account-deletion) cancels the deleted player's unfinished Exhibition rooms without recording a win or loss. Completed shared races retain the other player's results and display the former opponent as Deleted player.
- The first valid completion in server receipt order wins immediately and ends both runs, regardless of either score. A completion must arrive before the countdown deadline, where applicable, and before that player's run ends. Freeze the opponent's score and time when the race ends if their run is still active.
- If neither player completes the deal, compare the frozen scores once both runs have ended. Higher points win and equal points are a draw. This applies to two concessions, two timeouts, or a concession followed by a timeout.
- Game History shows the opponent, win/loss/draw, whether completion or points decided the result, both final scores, and each player's elapsed time and run-end status. The race Top 10 ranks the signed-in player's fastest completed runs within each draw setting, time mode, applicable countdown duration, and deal setting. Use server-recorded elapsed time with millisecond precision.

## Profiles

Track results separately for each mode. Show draws and abandoned matches separately where applicable. Use wins divided by wins plus losses for win rate.

## Exhibition release requirements

Both Exhibition formats require a client-generated command ID and expected board version for each submitted action. If a move response is lost, the client offers a retry with the original command even after receiving a fresh snapshot. A retry reuses the same ID and payload. The server identifies a previously committed command by match, player, and command ID, returns its recorded result, and leaves the board and receipt order intact. Persist the command result atomically with the action. For a new command, still check the expected board version. A reused ID with a different payload is rejected.

### Automated Player Exhibition verification

On December 11, 2026, the automated scenario passed in two isolated Chromium sessions against the disposable Aspire profile at `https://localhost:5175`, using the real server timers. Playwright dropped an HTTP 200 response after the second draw committed. **Retry move** sent the same command ID, payload, and expected version. The saved board stayed at version 2 with 22 stock cards and the same score. After the server showed the player as reconnecting, returning within grace restored the same board and original countdown. After a second disconnect outlasted grace, the returning player saw the concession with draw and undo disabled. The concession advanced the version once and kept the cards and score frozen. The other player could still draw, then conceded at the same score. Both sessions showed a points draw.

### HTTPS proxy verification

Before release, verify reconnect and lost-acknowledgment behavior through the local HTTPS proxy. Interrupt the stream, restore presence for Player Exhibition, and verify that a fresh snapshot reconciles the board, clock, opponent progress, and result. Drop the response after a move commits and retry with the original command ID. Confirm that the move, score, and any terminal result apply once. See the [release checks](same-deal-race.plan.md#before-release) and the [December 10 verification results](same-deal-race.plan.md#verification-on-2026-12-10), including the [two-browser pass through the named HTTPS proxy](same-deal-race.plan.md#two-browser-verification-through-the-named-https-proxy).
