# Installable web app

Serve Joelitaire from the same HTTPS origin as its API. Link a web app manifest with a stable app ID, launch URL, standalone display, and home-screen icons. Opening the installed app lands on the normal session entry point. Signed-in navigation and game rules are the same in a browser tab and in the installed window. Keep the header, gameplay, and footer inside the screen's safe area.

Gameplay requires the server to read boards, validate moves, and save results. The installed app uses the same authenticated requests and retry behavior as the browser. It does not store offline boards or queue moves for later submission.

## Light and dark appearance

The header offers a keyboard-accessible **Light mode** switch before and after sign-in, including during a game. Dark is the default. The chosen appearance applies immediately to the current screen and is saved in the browser across reloads. Switching appearance preserves the selected deck and the current deal.

In both appearances, normal text including secondary copy and status messages has at least 4.5:1 contrast against its surface. Essential control boundaries and visible keyboard focus have at least 3:1 contrast against adjacent surfaces. Check rest, hover, pressed and selected states. Tab to the appearance switch and game controls, and use arrow keys in menus to verify that the highlighted item has a visible outline. Preserve subtle decorative dividers. Use green for healthy status, amber for warnings and red for errors and destructive actions, with text identifying each status.

Keep the selected deck's own face colors in both appearances. Rank and suit text must have at least 4.5:1 contrast against the card face. Card and empty pile edges and keyboard focus indicators must have at least 3:1 contrast against the surrounding board. Selected cards and legal destinations use a two-tone outline so it remains visible on light and dark card faces. Check Classic, a light illustrated deck, and a dark illustrated deck in both appearances.

The [appearance browser scenarios](../src/Tests/Joelitaire.E2E/features/web-app.feature) verify keyboard focus in Home, Profile and a live deal. They check Classic and the rendered rank, suit and selection colors of a light and a dark illustrated deck, and confirm that the setting and deal survive a reload.

The [portrait browser scenarios](../src/Tests/Joelitaire.E2E/features/mobile-board.feature) verify that stock, waste, and all seven tableau columns fit a 320 CSS pixel viewport during touch play, and verify that rotating to landscape at 568 × 320 and 920 × 400 keeps all seven columns, the Draw Three waste fan, and the larger stock targets usable. They also verify that the compact landscape header groups score, time, and actions. They also verify that the portrait toolbar keeps Undo and the clock within the viewport and opens Concede through More actions. The [installation browser scenario](../src/Tests/Joelitaire.E2E/features/web-app.feature) verifies the manifest, standalone launch configuration, and served icons over HTTPS. On physical iPhone and Android devices, install from the browser, launch from the home screen, and play a saved deal in portrait.
