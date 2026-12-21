using Joelitaire.Foundations.Core;
using Xunit;

namespace Joelitaire.Foundations.Tests;

public sealed class AccountDeletionBarrierTests
{
    [Fact]
    public async Task Exclusive_deletion_waits_for_admitted_operations_and_blocks_new_ones()
    {
        var barrier = new AccountDeletionBarrier();
        using var first = await barrier.EnterAsync(false, CancellationToken.None);
        using var second = await barrier.EnterAsync(false, CancellationToken.None);
        var deletion = barrier.EnterAsync(true, CancellationToken.None).AsTask();
        var later = barrier.EnterAsync(false, CancellationToken.None).AsTask();
        Assert.False(deletion.IsCompleted);
        first.Dispose();
        Assert.False(deletion.IsCompleted);
        second.Dispose();
        using var exclusive = await deletion.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.False(later.IsCompleted);
        exclusive.Dispose();
        using var next = await later.WaitAsync(TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task Cancelled_deletion_reopens_admission()
    {
        var barrier = new AccountDeletionBarrier();
        using var current = await barrier.EnterAsync(false, CancellationToken.None);
        using var cancellation = new CancellationTokenSource();
        var deletion = barrier.EnterAsync(true, cancellation.Token).AsTask();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => deletion);
        using var next = await barrier.EnterAsync(false, CancellationToken.None);
    }
}
