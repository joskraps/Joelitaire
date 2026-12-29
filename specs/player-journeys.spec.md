# Player journeys

Use consistent names and a clear next action across Home, setup, play, results, and account pages. Keep the existing light and dark palettes and preserve keyboard and touch access.

- Home leads with **Continue playing** when a saved Single Player deal is active. Otherwise, lead with **Play Solitaire** and **Today’s challenge**. Organize playable modes under **Solo**, **Play with friends**, and **Ranked**. A new deal still opens setup and replaces the saved resume target only after creation succeeds. Describe Daily Solo’s three ranked attempts accurately.
- Co-op, shared-board competition, and Player Exhibition share the same create, join, invite, and ready sequence. Hosts can copy a direct invite link or share the room code. After sign-in, an invite link opens a confirmation screen with the room code filled in. Joining uses the existing server operation. Keep room creation, role, and ready state server-owned.
- Challenge and ranked entry pages put the current objective or rules, remaining attempts where applicable, and the primary start or resume action ahead of standings. Ranked Race shows time remaining on a ready offer using the server deadline.
- Keep gameplay controls in a consistent order. Show retry beside the controls and resend the original command. Require confirmation before conceding an individual run and explain when leaving affects both players. Results show the outcome and next action with a direct link to relevant history or standings.
- Include Game history in the account menu and preserve the selected history view in the URL. Invalid views default to Single Player history. Surface incoming invitations and requests above player search. Profile offers section shortcuts. Achievements shows earned badges and nearby milestones before the full collection.
- Account entry, recovery, confirmation, Support, and Privacy share a predictable heading and navigation pattern. Expired or invalid links give a recovery action. Successful sign-in returns to the original in-app destination when one exists.

Verify Home and game setup with and without a saved deal, game controls and outcomes, invitation links in a clean browser session, ranked ready offers, history deep links and browser Back, account and support navigation, and page layout at desktop and 320 CSS pixels.

The [Single Player](../src/Tests/Joelitaire.E2E/features/single-player.feature), [Private co-op](../src/Tests/Joelitaire.E2E/features/private-coop.feature), [Ranked Race](../src/Tests/Joelitaire.E2E/features/ranked-race.feature), and [Account pages](../src/Tests/Joelitaire.E2E/features/account-pages.feature) scenarios cover the shared paths through the live application.
