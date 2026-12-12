namespace Joelitaire.Modules.Race;

internal sealed class RaceReceiptQueue(TimeProvider time)
{
    private readonly object gate = new();
    private readonly Dictionary<Guid, Task> roomTails = [];
    private long receiptSequence;

    internal readonly record struct Receipt(DateTimeOffset At, long Sequence);

    internal Task<T> Enqueue<T>(Guid id, CancellationToken cancellation, Func<Receipt, Task<T>> operation)
    {
        lock (gate)
        {
            cancellation.ThrowIfCancellationRequested();
            var receipt = new Receipt(time.GetUtcNow(), ++receiptSequence);
            var previous = roomTails.GetValueOrDefault(id, Task.CompletedTask);
            var result = ExecuteAfterAsync(previous, receipt, operation);
            roomTails[id] = result;
            _ = RemoveCompletedTailAsync(id, result);
            return result;
        }
    }

    private async Task RemoveCompletedTailAsync(Guid id, Task completed)
    {
        try { await completed.ConfigureAwait(false); }
        catch { /* The caller observes operation failures. */ }

        lock (gate)
        {
            if (roomTails.GetValueOrDefault(id) == completed)
                roomTails.Remove(id);
        }
    }

    private static async Task<T> ExecuteAfterAsync<T>(Task previous, Receipt receipt, Func<Receipt, Task<T>> operation)
    {
        try { await previous.ConfigureAwait(false); }
        catch { /* A failed operation must not block subsequent receipts. */ }

        return await operation(receipt);
    }
}
