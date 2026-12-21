namespace Joelitaire.Modules.Race;

internal sealed record FriendView(string Id, string Username, string Status, bool Online);
internal sealed record InvitationView(Guid Id, string FriendId, string Username, string Mode, string Status,
    bool Incoming, Guid? RoomId, DateTimeOffset ExpiresAt, bool SenderSeen);
internal sealed record SocialView(FriendView[] Friends, InvitationView[] Invitations, string[] AvailableModes);
