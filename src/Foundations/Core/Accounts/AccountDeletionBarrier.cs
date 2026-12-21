namespace Joelitaire.Foundations.Core;

// Ordinary requests are concurrent. Deletion closes admission and drains admitted work before removing account data.
public sealed class AccountDeletionBarrier
{
    private readonly SemaphoreSlim admission = new(1, 1);
    private readonly object gate = new();
    private int active;
    private TaskCompletionSource? drained;

    public async ValueTask<IDisposable> EnterAsync(bool exclusive, CancellationToken cancellation)
    {
        await admission.WaitAsync(cancellation);
        if (exclusive)
        {
            try
            {
                Task pending;
                lock (gate) pending = drained?.Task ?? Task.CompletedTask;
                await pending.WaitAsync(cancellation);
                return new Lease(() => admission.Release());
            }
            catch
            {
                admission.Release();
                throw;
            }
        }

        lock (gate)
        {
            if (active++ == 0)
                drained = new(TaskCreationOptions.RunContinuationsAsynchronously);
        }
        admission.Release();
        return new Lease(Leave);
    }

    private void Leave()
    {
        lock (gate)
        {
            if (--active != 0) return;
            drained!.SetResult();
            drained = null;
        }
    }

    private sealed class Lease(Action release) : IDisposable
    {
        private Action? close = release;
        public void Dispose() => Interlocked.Exchange(ref close, null)?.Invoke();
    }
}
