# First playable milestone

Single Player implements server-side Klondike. Private two-player co-op is deferred and will reuse those rules. Player Exhibition is a separate preview with independent boards.

## Single Player

- Choose draw one or draw three, with unlimited stock passes, optional timing, and scoring. See the [Single Player spec](single-player.spec.md).
- Support undo from the first playable build. The server applies undo to the solo game state.
- Completing all four foundations records a win. Conceding records a loss.

## Signed-in home

Players can open solo play, see planned multiplayer modes, and view game history from [Home](player-home.spec.md). Co-op implementation is on hold while these solo features are being added.

## Solo API implementation

The authenticated API creates and reads games under `/api/solo` and applies actions under `/api/solo/{id}/actions`. Games are scoped to the signed-in player and persisted in SQL Server. See the [accounts spec](accounts.spec.md) and [saved solo games spec](solo-persistence.spec.md).

- A new deal has seven tableau columns with one face-up card each, 24 cards in stock, and empty waste and foundations. The response exposes only visible cards, stock and waste counts, and face-down tableau positions.
- Tableau stacks descend in alternating colors. An empty column accepts a king or king-led stack. Foundations build from ace to king by suit, in clubs, diamonds, hearts, spades order. The waste and foundations expose only their top card for moves.
- Drawing, recycling, and moving are separate actions. A successful solo move automatically reveals the new top tableau card when it was face down. Undo restores the move and the reveal together. Recycling preserves the original draw order for remaining cards.
- Undo restores the previous board, including stock order and card visibility, for up to 100 actions in an active game. Completing the foundations or conceding ends the game.
- After a legal solo move or draw, the server automatically finishes the deal if both the stock and waste are empty, every remaining tableau card is face up, and legal foundation moves from the tableau can place every remaining card. Drawing the final stock cards does not trigger a win while any cards remain in the waste. The player must play those cards before the server can finish the tableau. If the sweep cannot finish, keep the board produced by the player's action and allow play to continue. A successful sweep records one win and displays the finished board.
- Actions include a command ID and expected board version. A stale new action is rejected with HTTP 409. Retrying a committed action returns its original result. A rejected action leaves the board, version, and undo history intact.

## Solo browser board

At a fixed viewport width, the board keeps its position and card sizes as stock, waste, and move feedback update. A pending or retried race action shows feedback below the board. The same layout applies in Exhibition races. At portrait widths of 320 CSS pixels and up, keep stock, waste, foundations, and all seven tableau columns within the viewport without horizontal scrolling. Preserve the draw-three waste fan, tap selection and destinations, and visible card ranks and suits. The Draw and Recycle controls and the waste cards identify their piles without visible stock or waste labels. Expose the current stock and waste counts as accessible descriptions. Long columns can scroll vertically, including when a swipe starts on a card. Tap a source and destination for moves in any direction. On short landscape screens, place the stock, waste, and foundations alongside the seven tableau columns. Keep the mode title compact in both orientations. In short landscape viewports, use a wider stock and top waste card beside the tableau, with the four foundations underneath. Keep the draw-three fan and enlarge rank and suit markings, including the exposed marks in stacked columns. Let cards grow with the available viewport height while keeping vertical scrolling for long columns and avoiding horizontal scrolling. In phone portrait, keep Undo and the active clock in a toolbar near the bottom of the screen. In short landscape, show the player's score and clock in the compact game header alongside Undo and Help. Put Concede under More actions in both layouts and keep the Solo confirmation within reach. A Help button opens a dismissible dialog with controls and Klondike rules. Escape or Close returns focus to Help without sending a game action or pausing a running timer.

Drag a face-up card or stack to a tableau column or foundation. A shadowed preview of the selected card and all face-up cards stacked on it follows the pointer, preserving the overlap. The original cards dim during the drag. Outline the legal destination under the pointer in amber using the visible board. Clear the hint on cancellation or release. Releasing outside a destination restores the original appearance. The server still validates submitted moves. Selecting a card or stack and then a destination also works with clicks, taps, or the keyboard. Highlight legal destinations for the selected cards using the visible board and expose the hint to assistive technology. Remove the hints on deselection or a new board version. Double-click the top waste card or a face-up top tableau card to move it to its suit foundation when it is the next rank required. An empty foundation accepts an ace. If the card cannot advance the foundation, double-clicking leaves the board unchanged. All moves use the same server validation. Provide controls for stock draw and recycle, undo, and confirmed concession. Show illegal-action feedback and refresh after a stale-version error. Render only server-returned board state. Keep the current deal in the browser tab across reloads and API restarts, and offer a new deal if the saved deal is unavailable or ends.

## Private two-player co-op

- Two signed-in players share one board. The host shares an invite code and starts the match once both players are ready.
- Players alternate turns. One legal action or a voluntary pass ends a turn. Moving a card or stack, flipping a face-down tableau card, drawing from the stock, and recycling the stock each count as an action. A rejected move leaves the current player’s turn intact.
- Drawing hands play to the other player, who gets first use of the revealed card.
- A disconnected player can rejoin the same match and reclaim their seat. If a player misses their turn past the grace period, the server passes automatically. If the player stays away beyond the abandonment threshold, the match ends as abandoned. Tune the timeout lengths during playtesting.

## Outcomes and profiles

- Completing all four foundations gives both co-op players a win.
- Mutual concession gives both co-op players a loss. Repeated stock cycles and passes alone do not trigger a loss.
- If one player leaves the match, record it as abandoned and count no loss for either player.
- Track solo and co-op records separately. Show abandoned games separately from wins and losses. Calculate win rate as wins divided by wins plus losses.

## Playtest acceptance

A player can sign in, play solo, and undo a move. Google sign-in is available when configured. When private co-op is implemented, verify that two signed-in players can join a private room by code, start a match, alternate legal actions on the same board, reconnect to their seats, and see the recorded outcome in their profiles.
