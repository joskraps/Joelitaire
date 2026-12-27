# Deck themes and supporter pack

Classic is free. The supporter pack unlocks all ten illustrated decks for the signed-in account. The same entitlement applies across devices. Deployment grants the pack to the existing account named `joskraps2` by storing a grant on its immutable account ID during the Accounts migration. If the account is absent when the migration runs, the migration grants nothing. Deleting the account removes its grant. A later account with the same username does not inherit it.

## Settings and play

Open **Profile → Appearance** to see Classic and all ten illustrated decks. Choosing a locked deck shows its public concept preview and indicates that it requires the supporter pack. Choosing an available deck applies it immediately. The browser remembers the last available choice. If the current account cannot use that choice, the board uses Classic.

Every shared Klondike board uses the selected deck for stock and hidden cards, and uses a separate illustrated face for visible cards and drag previews. Theme colors and suit pips identify number cards. Each suit and court rank has its own illustration. The ace of spades, queen of hearts, and king of diamonds use their concept-sheet artwork. Other aces use a large suit pip. The client renders both corner indices from the actual rank and suit. Card backs appear only on face-down cards. Deck selection affects only local presentation and never alters gameplay, scores or mode availability.

## Asset delivery

Concept previews are public static web assets. Full-size card backs are provisioned separately in the API's private artwork directory. The same-origin GET /api/account/deck-themes/{deckId}/{artwork} (back, ace-spades, or a court rank followed by its suit) requires a valid account session and checks the current supporter grant on the server. Anonymous requests receive 401, signed-in accounts without the grant receive 403 for known decks, and unknown or missing artwork receives 404 for entitled sessions. Successful artwork responses use private, no-store caching. The server never accepts an account ID or a grant value from the client.

The launch supports an administrative grant only. A future checkout can grant the same entitlement after a verified, idempotent payment confirmation. Artwork already distributed publicly can remain in players' possession.

## Verification

Verify that the pre-existing account receives access once, that a free account can preview but cannot apply a paid deck, and that the artwork endpoint rejects direct anonymous and unentitled requests. Sign in with an entitled account, apply a deck, reload a saved game, and verify its card back. Sign out and sign in without the grant to verify the fallback to Classic. The [account pages browser scenarios](../src/Tests/Joelitaire.E2E/features/account-pages.feature) cover opening previews and deck settings.
