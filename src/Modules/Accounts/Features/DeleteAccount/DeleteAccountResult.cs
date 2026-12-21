namespace Joelitaire.Modules.Accounts;

public enum DeleteAccountStatus { Deleted, Unauthorized, InvalidPassword, RecentSignInRequired, Conflict }
public sealed record DeleteAccountResult(DeleteAccountStatus Status, IReadOnlyList<string>? AffectedPlayers = null);
