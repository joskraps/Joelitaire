namespace Joelitaire.Modules.Race;

public sealed record FriendView(string Id, string Username, string Status, bool Online);
public sealed record InvitationView(Guid Id, string FriendId, string Username, string Mode, string Status,
    bool Incoming, Guid? RoomId, DateTimeOffset ExpiresAt, bool SenderSeen);
public sealed record SocialView(FriendView[] Friends, InvitationView[] Invitations, string[] AvailableModes);
