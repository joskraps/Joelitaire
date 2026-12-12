using Xunit;

namespace Joelitaire.Modules.Race.Tests;

public sealed class RaceReceiptQueueTests
{
    [Fact]
    public async Task Same_time_receipts_wait_in_room_order_while_other_rooms_can_proceed()
    {
        var queue = new RaceReceiptQueue(new FixedTime());
        var room = Guid.NewGuid();
        var firstMayFinish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        var first = queue.Enqueue(room, timeout.Token, async receipt =>
        {
            await firstMayFinish.Task.WaitAsync(timeout.Token);
            return receipt;
        });
        var second = queue.Enqueue(room, timeout.Token, Task.FromResult);
        var otherRoom = queue.Enqueue(Guid.NewGuid(), timeout.Token, Task.FromResult);

        await otherRoom.WaitAsync(timeout.Token);
        Assert.False(second.IsCompleted);
        firstMayFinish.SetResult();

        var firstReceipt = await first.WaitAsync(timeout.Token);
        var secondReceipt = await second.WaitAsync(timeout.Token);
        Assert.Equal(firstReceipt.At, secondReceipt.At);
        Assert.True(firstReceipt.Sequence < secondReceipt.Sequence);
    }

    [Fact]
    public async Task Failed_receipt_does_not_block_the_next_move()
    {
        var queue = new RaceReceiptQueue(new FixedTime());
        var room = Guid.NewGuid();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        var failed = queue.Enqueue<int>(room, timeout.Token, _ => Task.FromException<int>(new InvalidOperationException()));
        var next = queue.Enqueue(room, timeout.Token, _ => Task.FromResult(42));

        await Assert.ThrowsAsync<InvalidOperationException>(() => failed);
        Assert.Equal(42, await next.WaitAsync(timeout.Token));
    }

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch;
    }
}
