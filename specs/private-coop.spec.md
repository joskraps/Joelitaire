# Private co-op

Two signed-in players share one Draw One Klondike board. Host creates a private room and shares its invite code. Guest joins by code; both ready, then host starts. Players can independently set or withdraw readiness at the same time while the lobby is open. Only room participants can read boards or submit actions. Resume with the room link or the active room list. Enable preview with GameModes:PrivateCoop.

The private room lobby uses the shared centered configuration card with a readable, selectable invite code, connection and readiness status, and full-width Ready, Start, and Leave actions. The Rooms link returns to room entry. The same layout applies to shared-board competition. Keep the compact gameplay header once the board opens. [Design system](../DESIGN.md#page-hierarchy-and-navigation)

Host acts first. Each accepted move, draw, recycle, explicit flip of an exposed face-down tableau card, or voluntary pass hands the turn to the partner. Cards do not flip automatically. Completing all foundations gives both players a win. Undo is unavailable, and there is no score or countdown. Invalid actions and stale versions leave the board and turn intact. Commands carry a unique ID and expected version. Replaying an accepted command returns the original result; different payloads with the same ID are rejected.

Either player may propose concession or withdraw their proposal concurrently with the other player's choice. Both must agree to record a loss. Leaving an active game abandons it for both without a loss. Leaving a lobby cancels it without a recorded result. Concession and leaving require explicit actions separate from turn play.

[Account deletion](accounts.spec.md#account-deletion) cancels an open lobby or abandons an active game. Retain completed shared results with an anonymous partner identifier so the remaining player's history and partner milestones stay available.

A presence heartbeat runs every five seconds. After 15 seconds without contact, automatically pass a disconnected player's turn once it has been available for 15 seconds. After 75 seconds without contact, abandon the game. An occupied seat remains assigned to its account until settlement; reconnecting reloads the shared board and turn. The worker advances these deadlines even if both players are offline. Use committed SQL state for ordering and publish room updates privately. A reconnect refreshes the latest snapshot.

Your stats and Game History show private co-op wins, losses and abandoned games separately. Win rate is wins divided by wins plus losses. Lobby cancellations do not count. Keep normal Solo, challenge, exhibition and ranked results independent.

Verify membership, two ready players and host start, alternate moves and explicit flips, stale and replayed actions, saved board and turn on reconnect, automatic pass and abandonment, mutual concession and separate account totals. Verify mobile board layout and the private invite flow in two browser sessions.

The [private co-op browser scenario](../src/Tests/Joelitaire.E2E/features/private-coop.feature) verifies the two-player invite, shared board, reload, turns, concession and history.

Both participants receive Better Together on their first win, In Sync after five wins, Dynamic Duo on their second win with the same partner, and Team Player after winning with three distinct partners. Qualifying historical wins count. Seat changes do not affect partner identity. Losses, abandonment, and cancelled rooms do not count. Display artwork and progress in Achievements and the earned preview in the footer.
