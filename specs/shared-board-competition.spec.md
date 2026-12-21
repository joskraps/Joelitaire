# Shared-board competition

Two players compete on one private Draw One Klondike board. Reuse the private co-op invite, readiness, alternate-turn, explicit-flip, receipt, and reconnect lifecycle. Keep competition room access, history and badges separate. The host takes the first turn. No Undo or countdown.

Each player's score starts at zero. The server awards ten points for first placing a card in its foundation, five for revealing a hidden tableau card, and five for first placing a card from the waste onto the tableau. Reversing a foundation move costs ten points. Recycling costs twenty. Repeated placements of the same card cannot earn the same award again. Draw and pass score zero. Scores belong to the player who makes the legal move.

When all foundations are complete, each player receives the shared 2,000-point completion bonus once. Scores use the shared -999 to +999 base bound. Both players share the same completed or unfinished board, so a completion bonus does not decide which player wins. Highest displayed score wins, equal scores draw.

Two consecutive voluntary passes or two stock recycles without a productive scoring move settle the unfinished board on points. A productive placement or reveal resets the recycle count. Automatic disconnect passes do not count toward voluntary passes. After 75 seconds of absence, a disconnected player forfeits if the opponent has not also exhausted the reconnect window; simultaneous expired seats abandon the game. A player may concede or leave after start to forfeit immediately. Lobby cancellation does not count.

[Account deletion](accounts.spec.md#account-deletion) cancels a lobby or abandons an active competition without awarding a win. Retain the other player's completed results with an anonymous opponent identifier.

Record separate wins, losses, draws, abandonment, final scores and settlement reason. Earn First Challenger for a points or completion victory, Foundation Finisher for a victory on a completed board, Tactical Victory for a points win on an unfinished board, and Board Champion for five victories decided by play. Equal scores and forfeits do not count toward these badges. Historical qualifying victories count and appear in the private Achievements gallery and status bar.

Verify invite and mode isolation, strict turns, score ownership, scoring replay and repeated placements, tied scores, stalled boards, forfeits and reconnects, and history and badges for each player.

The [competition browser scenario](../src/Tests/Joelitaire.E2E/features/shared-board-competition.feature) exercises two sessions, independent scores, 320-pixel gameplay, shared turns, pass settlement and history.
