using System.Security.Claims;
using Joelitaire.Foundations.Shared;
using Microsoft.AspNetCore.SignalR;

namespace Joelitaire.Foundations.Web;

internal sealed class PlayerHubIdentity : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) => connection.User?.FindFirstValue(PlayerClaims.Subject);
}
