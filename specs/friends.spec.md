# Friends and direct invitations

Signed-in players open Friends from the account menu. Search by exact username, send a request, see incoming and outgoing requests, accept or decline incoming requests, cancel outgoing requests, and remove accepted friends. A pair can have one pending or accepted relationship regardless of direction. Requests and friendships persist. Only the recipient can accept, and only participants can read or change their relationship.

Accepted friends can see each other's online status. An authenticated client sends presence every 20 seconds; last contact within 60 seconds means online. Presence is advisory and never determines game turns or forfeits. Search results and pending requests do not expose presence or private account details.

Invite an accepted friend to Private Co-op, Player Exhibition, or Shared-board Competition when that mode is enabled. Invitations persist for ten minutes and can be accepted, declined or cancelled. The invite recipient alone can accept. Acceptance atomically creates a room with the inviter as host and recipient as guest, preserving one room across repeated accepts. Neither is readied automatically. Accepted invitations link both players to the room and remain visible on Friends until 24 hours after the original invitation's expiry. Removing a friendship cancels its outstanding invitations. Disable or expire a pending invitation when it can no longer be accepted. Ranked Race and Bot Exhibition use their existing entry points.

The signed-in header shows a compact notification count for new friend requests, incoming game invitations and accepted outgoing invitations until the host opens the room. Realtime updates refresh notifications, and polling recovers missed notifications. Friends can accept, decline, cancel or open an accepted invitation from that page, including on a phone. No messages, email addresses or public presence directory are exposed.

[Account deletion](accounts.spec.md#account-deletion) removes all relationships, invitations and presence for the deleted account. Affected players refresh the updated list after their event streams reconnect.

Verify duplicate or crossed requests, unauthorized changes, removal, invitation expiry and retry, cross-mode and disabled-mode rejection, account isolation, presence expiry, and direct entry into all three private room types.

Race owns friendship, presence, and invitation operations. Social routes dispatch through Mediator and map operation outcomes to the existing HTTP responses. Accounts supplies exact username lookup, account ID lookup, and batched username projections. Keep invitation acceptance and room creation on the existing Race transaction and publish social notifications after commit.

The [Friends browser scenario](../src/Tests/Joelitaire.E2E/features/friends.feature) verifies search, live notifications, acceptance, online status, a direct competition invitation and shared room links at narrow screen width.

See [abuse protection](abuse-protection.spec.md#limits) for search, request and invitation abuse limits.
The Friends page uses the shared account navigation, a search card with pending and result feedback, distinct invitation and request panels, and a responsive equal-height friend card grid. Show readable player names, explicit online/offline and request status, aligned game selection and primary invite actions. Keep incoming accept actions prominent and secondary actions distinct. Empty lists, loading, errors and retry appear in the relevant panel. Verify the page at desktop and 320 CSS pixel widths with no page-level horizontal overflow. Follow [DESIGN.md](../DESIGN.md#account-and-results-pages).
