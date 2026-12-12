# API and account boundaries

Use the authenticated request's PlayerSession identity for ownership and room membership. Apply those predicates in server reads and mutations, including profile results and live subscriptions. Use the game-mode availability check for restricted mode entry points.

Clients send settings and action intents with expected board versions where applicable. Server state supplies legal moves, scores, time and outcome. Follow the slice's status and error conventions for invalid, unauthorized and stale requests. Use the shared web transport and request header for same-origin API calls.

Project game state for the recipient before sending it. Public progress can include score, foundation count and status. Hidden card identities, unrevealed stock, opponent boards in independent races and stored solutions stay server-side.
