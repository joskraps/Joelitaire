# Deck themes

Signed-in players can open **Profile → Appearance** and choose Classic or any of the ten illustrated decks. Settings show the selected card back and representative face artwork for each illustrated deck. Changes apply immediately and persist in the current browser, including when reopening a saved game. Classic is the default if no saved theme is available.

Every shared Klondike board uses the selected deck for stock and hidden cards, and applies its face palette and decorative artwork to visible cards and drag previews. Rank and suit remain foreground text. Theme selection affects only presentation on this browser.

## Verification

Select an illustrated deck, verify its preview, and load a game. Check face-up cards, the stock, a hidden card, and a dragged card. Reload, check that the selection persists, then return to Classic.

The [account pages browser scenarios](../src/Tests/Joelitaire.E2E/features/account-pages.feature) cover choosing a deck and reloading a saved deal.

## Future supporter pack

Keep the deck IDs stable when adding account-level purchase entitlements. Use a server-owned catalog to associate decks with packs and an idempotent payment webhook to grant the pack after payment confirmation. Send the signed-in player's allowed deck IDs to both Settings and gameplay. If a selected deck is unavailable, use Classic. Locked decks can use separate public previews. To restrict access to full assets, move them out of the public build and serve them from authorized storage after checking the entitlement. Artwork distributed during the free preview can remain in players' possession. Decide which themes join the pack and whether to grandfather early users before announcing a paid release.
