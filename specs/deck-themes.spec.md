# Deck themes and supporter pack

Classic is free. The supporter pack unlocks all thirty illustrated decks for the signed-in account. The same entitlement applies across devices. Deployment grants the pack to the existing account named `joskraps2` by storing a grant on its immutable account ID during the Accounts migration. If the account is absent when the migration runs, the migration grants nothing. Deleting the account removes its grant. A later account with the same username does not inherit it.

## Settings and play

Open **Profile → Appearance** to see Classic and all thirty illustrated decks in an alphabetized dropdown with a preview thumbnail for every deck. The dropdown scrolls within the viewport and supports keyboard selection. Choosing a locked deck shows its public concept preview and indicates that it requires the supporter pack. Choosing an available deck applies it immediately. The browser remembers the last available choice. If the current account cannot use that choice, the board uses Classic.

Every shared Klondike board uses the selected deck for stock and hidden cards, and uses a separate illustrated face for visible cards and drag previews. Theme colors and suit pips identify number cards. Each suit and court rank has its own illustration. The ace of spades uses the concept-sheet artwork, and the court portraits use the matching court sheet. Other aces use a large suit pip. The client renders both corner indices from the actual rank and suit. Card backs appear only on face-down cards. Deck selection affects only local presentation and never alters gameplay, scores or mode availability.

## Asset delivery

Concept previews are public static web assets. Each theme's back PNG and illustrated face WebP sheet are provisioned in the API's private artwork directory. Same-origin GET requests to `/api/account/deck-themes/{deckId}/back` or `/api/account/deck-themes/{deckId}/faces` require a valid account session and check the current supporter grant on the server. Anonymous requests receive 401, signed-in accounts without the grant receive 403 for known assets, and unknown or missing artwork receives 404 for entitled sessions. Successful artwork responses use private, no-store caching. The server never accepts an account ID or a grant value from the client.

The launch supports an administrative grant only. A future checkout can grant the same entitlement after a verified, idempotent payment confirmation. Artwork already distributed publicly can remain in players' possession.

## Card artwork creation

Create a 52-card checklist for each deck. Give it one row per rank from ace through king and one column per suit. Record the artwork file or rendering recipe for each of the 52 cells, plus a separate entry for the card back. A concept sheet is a style reference. A deck is ready when every checklist entry maps to a playable card or the back.

- Give each of the twelve court cards its own illustration. Check the jack, queen, and king of all four suits individually, including when the art comes from a generated contact sheet. Check that each crop contains only its intended portrait.
- Give each ace artwork or a rendering recipe for its own suit. For ranks two through ten, a shared layout recipe is acceptable when it renders exactly that rank's number of pips in the correct suit.
- Pack the illustrated faces into a 4×4 WebP sheet with equal portrait cells, using `node scripts/pack-deck-artwork.cjs <source-directory> <output-directory>`. Columns from left to right are clubs, diamonds, hearts, and spades. Rows from top to bottom are jack, queen, king, and ace. Leave cells without artwork transparent. The current themes use only the spade cell in the ace row. The client needs a mapping for any newly illustrated aces. Keep the back in its own PNG and store both playable files outside public Git and the public web root.
- Choose a card-face color sampled from the deck's artwork palette and distinct suit colors that remain readable on it. Author face illustrations with a transparent background so the deck's face color shows around each illustration. For existing flat artwork, remove only the edge-connected backdrop and inspect the resulting edges against that color. Preserve ink, interior highlights, and intentional ornamental borders and paper inside frames. If the original crop cuts a border or figure, recrop from its source sheet or replace that cell before packing. Leave at least 10 pixels of transparent space on all four sides of each 225 × 300 sprite cell. Use the same palette across all 52 cards. The back keeps its original artwork.
- Register the palette in the deck catalog as `paper` for the face background, `ink` for clubs and spades, and `red` for diamonds and hearts. Use these same colors when building the public preview. Each suit color must have at least 4.5:1 contrast against the face background so the generated pips and corner indices stay readable. The board tests enforce this for every registered illustrated deck. Keep the private asset release's palette manifest in sync with the catalog.
- Render both corner indices from the game's actual rank and suit. Keep artwork clear of the indices, preserve the red and black suit distinction, and keep the top index readable at the smallest supported width in an overlapping stack. Use back art on face-down cards and the stock.
- Leave visible padding around the pips and illustration, with clear space between the artwork area and the corner indices. The artwork area has no generic outline. An intentional frame can be part of an illustration. Keep spacing balanced and leave a clear gap between neighboring pips, including on nines and tens. Check these gaps at desktop and phone widths.
- In overlapping stacks, show the covered card's index only where the card is exposed. The next card in the stack must cover the previous card's artwork and lower-right index. Check this in the tableau, the fanned waste, and drag previews.
- Render illustrated courts and the ace of spades in a single centered artwork area sized relative to the whole card. Use the same proportions across viewport sizes, keep sprite cells isolated, and reserve both corner indices. Give themed faces and backs one shared outer edge. Fit the back artwork proportionally so its ornamental frame stays visible. Retain the suit-pip fallback while an illustration is unavailable.
- Review a contact sheet rendered by the game in rank and suit order. Check all 52 mappings for missing, duplicate, or misassigned court illustrations and incorrect pip counts. At phone and desktop widths, check that no neighboring sprite cell is visible and that stock, tableau, waste, foundations, and drag previews use the expected art. Compare playable examples with the public preview. Verify the private bundle contains both playable files for each theme and that a signed-out or unentitled player cannot retrieve either. When changing encoding or sheet dimensions, compare cold artwork bytes and image requests for a back-only view, a representative opening board, and all illustrations.

## Verification

Verify that the pre-existing account receives access once, that a free account can preview but cannot apply a paid deck, and that the artwork endpoint rejects direct anonymous and unentitled requests. Sign in with an entitled account, apply a deck, reload a saved game, and verify its card back. Sign out and sign in without the grant to verify the fallback to Classic. The [account pages browser scenarios](../src/Tests/Joelitaire.E2E/features/account-pages.feature) cover opening previews and deck settings.

### Sprite load comparison

The figures use cold image payload bytes averaged over the ten launch decks. They exclude response headers and public previews. The representative opening shows the ace of spades, queen of diamonds, king of spades, jack of spades, and stock. The opening request count for the sprite was checked in Chromium at desktop and phone widths.

| Artwork displayed | Separate PNGs | Back PNG and face WebP |
| --- | --- | --- |
| Back only | 1 request, 140 KiB | 1 request, 140 KiB |
| Representative opening | 5 requests, 669 KiB | 2 requests, 436 KiB |
| All illustrated cards and back | 14 requests, 2,000 KiB | 2 requests, 436 KiB |

A deal with just one illustrated face can download more bytes up front because the first face fetches the whole sheet.
