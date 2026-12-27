# Deck themes and supporter pack

Classic is free. The supporter pack unlocks all ten illustrated decks for the signed-in account. The same entitlement applies across devices. Deployment grants the pack to the existing account named `joskraps2` by storing a grant on its immutable account ID during the Accounts migration. If the account is absent when the migration runs, the migration grants nothing. Deleting the account removes its grant. A later account with the same username does not inherit it.

## Settings and play

Open **Profile → Appearance** to see Classic and all ten illustrated decks. Choosing a locked deck shows its public concept preview and indicates that it requires the supporter pack. Choosing an available deck applies it immediately. The browser remembers the last available choice. If the current account cannot use that choice, the board uses Classic.

Every shared Klondike board uses the selected deck for stock and hidden cards, and uses a separate illustrated face for visible cards and drag previews. Theme colors and suit pips identify number cards. Each suit and court rank has its own illustration. The ace of spades, queen of hearts, and king of diamonds use their concept-sheet artwork. Other aces use a large suit pip. The client renders both corner indices from the actual rank and suit. Card backs appear only on face-down cards. Deck selection affects only local presentation and never alters gameplay, scores or mode availability.

## Asset delivery

Concept previews are public static web assets. Full-size card backs are provisioned separately in the API's private artwork directory. The same-origin GET /api/account/deck-themes/{deckId}/{artwork} (back, ace-spades, or a court rank followed by its suit) requires a valid account session and checks the current supporter grant on the server. Anonymous requests receive 401, signed-in accounts without the grant receive 403 for known decks, and unknown or missing artwork receives 404 for entitled sessions. Successful artwork responses use private, no-store caching. The server never accepts an account ID or a grant value from the client.

The launch supports an administrative grant only. A future checkout can grant the same entitlement after a verified, idempotent payment confirmation. Artwork already distributed publicly can remain in players' possession.

## Card artwork creation

Create a 52-card checklist for each deck. Give it one row per rank from ace through king and one column per suit. Record the artwork file or rendering recipe for each of the 52 cells, plus a separate entry for the card back. A concept sheet is a style reference. A deck is ready when every checklist entry maps to a playable card or the back.

- Give each of the twelve court cards its own illustration. Check the jack, queen, and king of all four suits individually, including when the art comes from a generated contact sheet. Check that each crop contains only its intended portrait.
- Give each ace artwork or a rendering recipe for its own suit. For ranks two through ten, a shared layout recipe is acceptable when it renders exactly that rank's number of pips in the correct suit.
- Render both corner indices from the game's actual rank and suit. Keep artwork clear of the indices, preserve the red and black suit distinction, and keep the top index readable at the smallest supported width in an overlapping stack. Use back art on face-down cards and the stock.
- Leave visible padding between the inner border and the outermost pips or illustration. Keep the spacing balanced across the frame and leave a clear gap between neighboring pips, including on nines and tens. Check these gaps at desktop and phone widths. Scale the pips and portraits as needed to preserve the padding and keep the corner indices clear.
- In overlapping stacks, show the covered card's index only where the card is exposed. The next card in the stack must cover the previous card's artwork and lower-right index. Check this in the tableau, the fanned waste, and drag previews.
- Review a contact sheet rendered by the game in rank and suit order. Check all 52 mappings for missing, duplicate, or misassigned court illustrations and incorrect pip counts. Compare playable examples with the public preview. Check stock, tableau, waste, foundations, and drag previews at desktop and phone widths. Verify the private bundle contains every required art file and that a signed-out or unentitled player cannot retrieve it.

## Verification

Verify that the pre-existing account receives access once, that a free account can preview but cannot apply a paid deck, and that the artwork endpoint rejects direct anonymous and unentitled requests. Sign in with an entitled account, apply a deck, reload a saved game, and verify its card back. Sign out and sign in without the grant to verify the fallback to Classic. The [account pages browser scenarios](../src/Tests/Joelitaire.E2E/features/account-pages.feature) cover opening previews and deck settings.
