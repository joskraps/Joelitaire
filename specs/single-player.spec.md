# Single Player settings, timer, and scoring

- Home calls the mode Single Player. New game on Home opens setup. Resume deal opens the active saved game. Before dealing, choose Draw one (Klondike) or Draw three. Draw one is the default. Draw three turns over up to three cards, in stock order. Only the top waste card is playable. Show up to three revealed waste cards as an overlapping stack from left to right, with each rank and suit visible and the playable card on top. Recycling preserves the remaining stock order.
- A timer is optional and off by default. Turning it on defaults to three minutes. Players can choose a whole number of minutes from 1 to 30. The server starts and persists the deadline when it creates the deal. Leaving, reloading, signing out, and undoing never pause or reset it. At the deadline the server records a loss and stops accepting moves; keep the score earned so far.
- New games start at zero. Award 10 points per net card added to the foundations, 5 per face-down tableau card revealed, and 5 for a successful waste-to-tableau move. Moving off a foundation costs 10. Recycling the stock costs 20 on every cycle. Drawing and conceding have no direct point effect. Scores can be negative. Apply foundation points to auto-completion moves as well.
- On a timed win, add one point per full 10 seconds remaining. Undo restores the previous board and score, including a recycle penalty when that recycle is undone. Undo cannot change the deadline or undo a completed game.
- A game snapshot read can show a deadline that has already expired. The timeout worker or a game action persists the result and its completion event.
- Persist draw count, configured timer duration, deadline, final score, and timeout with the game. History shows draw count, outcome, and score. Legacy games keep their original draw-one and untimed rules and have an unavailable score.
- Players submit only game options when creating a deal and action intents with a command ID and an expected board version afterward. If acknowledgment is lost, the UI offers to retry the original submission. The server returns the committed result without changing the board or recording a second outcome. The server owns the deck, move legality, timestamp, score, undo, and outcome. Responses expose visible cards and a public timer/score view. Game history reads the persisted result.
- Keep the scoring policy in the shared Gameplay module so later modes can reuse or explicitly adapt it.

The [Single Player browser scenario](../src/Tests/Joelitaire.E2E/features/single-player.feature) covers starting a Draw Three deal, restoring the saved board after reload, and seeing the final score in Game History after conceding.

The [mobile board browser scenarios](../src/Tests/Joelitaire.E2E/features/mobile-board.feature) verify touch selection in Chromium and WebKit and drag cancellation in Chromium. The [Single Player browser scenario](../src/Tests/Joelitaire.E2E/features/single-player.feature) verifies that successive keyboard draws keep focus on the stock control.

See the [Single Player ladders proposal](single-player-ladder.spec.md) for ranked solo play.

The [shared game scoring spec](scoring.spec.md#completion-precedence) defines the approved completion rule. The completion award and scoring bounds are pending implementation.
