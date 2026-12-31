using Joelitaire.Foundations.Web;

namespace Joelitaire.Modules.Race;

internal sealed class FriendRequestAdmission : IDisposable
{
    private readonly SlidingWindowAdmission limiter = new(3, TimeSpan.FromMinutes(10), segments: 10);

    internal IResult? CheckFriendRequest(HttpContext context, string player, string friend) =>
        limiter.Check(context, $"{player}:{friend.ToUpperInvariant()}");

    public void Dispose() => limiter.Dispose();
}
