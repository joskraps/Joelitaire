namespace Joelitaire.Modules.Accounts;

internal sealed class AccountSessionConnections
{
    private readonly object gate = new();
    private readonly Dictionary<string, HashSet<HttpContext>> active = [];

    internal void Track(string player, HttpContext context)
    {
        lock (gate)
        {
            if (!active.TryGetValue(player, out var connections))
                active.Add(player, connections = []);
            connections.Add(context);
        }
    }

    internal void Untrack(string player, HttpContext context)
    {
        lock (gate)
        {
            var connections = active[player];
            connections.Remove(context);
            if (connections.Count == 0)
                active.Remove(player);
        }
    }

    internal void Disconnect(string player)
    {
        HttpContext[] connections;
        lock (gate)
            connections = active.TryGetValue(player, out var tracked) ? [.. tracked] : [];

        foreach (var context in connections)
            context.Abort();
    }
}
