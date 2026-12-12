# Realtime game changes

Use the [multiplayer spec](../../specs/multiplayer-modes.spec.md) for time, finish ordering, reconnect and audience rules. The existing RealtimePublisher supports SignalR and server-sent events. Current Exhibition clients use server-sent events for game updates and authenticated requests for actions.

Publish recipient-specific projections after committed state changes. Preserve server receipt ordering and version checks on race actions. Ignore stale snapshots on the client and read a fresh snapshot when a stream reconnects. Treat connection quality as advisory. Match presence heartbeats track connection state while realtime pushes deliver board and progress changes.
