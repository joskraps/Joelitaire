# Public homepage and how-to-play guide

The homepage at `/` introduces Joelitaire and links to the guide and game. The guide at `/how-to-play/` explains the goal, tableau, foundations, stock, and draw settings. Both pages render their full content in the initial HTML and can be read without JavaScript, an account, or an API request.

The Play link opens the game at `/play/`. Existing root hash URLs, including invitations, account recovery and external sign-in callbacks, redirect into the game and preserve their parameters. The public homepage remains available at the bare root.

Each public page has its own title, description, canonical URL and Open Graph metadata. The sitemap lists the two public pages as absolute URLs under the configured public origin. The production web server redirects the guide URL without a trailing slash to its canonical path and returns 404 for unknown paths.

The [public site browser scenarios](../src/Tests/Joelitaire.E2E/features/public-site.feature) verify links and canonical metadata with JavaScript disabled, the two sitemap entries, navigation into the game, and a legacy account help link. Keep the signed-in behavior in the [player home spec](player-home.spec.md).
