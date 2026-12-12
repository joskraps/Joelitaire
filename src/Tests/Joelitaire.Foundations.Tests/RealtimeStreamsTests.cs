using Joelitaire.Foundations.Web;
using Xunit;

namespace Joelitaire.Foundations.Tests;

public sealed class RealtimeStreamsTests
{
    [Fact]
    public async Task Streams_are_account_scoped_and_keep_the_newest_buffered_events()
    {
        var streams = new RealtimeStreams();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await using var owner = streams.Read("owner", timeout.Token).GetAsyncEnumerator();
        await using var other = streams.Read("other", timeout.Token).GetAsyncEnumerator();
        Assert.True(await owner.MoveNextAsync());
        Assert.True(await other.MoveNextAsync());
        Assert.Equal("connected", owner.Current.EventType);

        var sequence = Enumerable.Range(0, 33).Select(i => new RealtimeMessage(Guid.NewGuid(), "test.update", i)).ToArray();
        foreach (var item in sequence) Assert.Equal("queued", streams.Publish("owner", item));
        Assert.Equal("no_subscriber", streams.Publish("unknown", sequence[0]));
        for (var index = 1; index < sequence.Length; index++)
        {
            Assert.True(await owner.MoveNextAsync());
            Assert.Equal(sequence[index].Id.ToString(), owner.Current.EventId);
        }

        var ownMessage = new RealtimeMessage(Guid.NewGuid(), "test.private", new { });
        Assert.Equal("queued", streams.Publish("other", ownMessage));
        Assert.True(await other.MoveNextAsync());
        Assert.Equal(ownMessage.Id.ToString(), other.Current.EventId);
    }

    [Fact]
    public async Task Account_stream_limit_releases_slots_when_a_reader_disconnects()
    {
        var streams = new RealtimeStreams();
        var open = Enumerable.Range(0, 8).Select(_ => streams.Read("owner", CancellationToken.None).GetAsyncEnumerator()).ToArray();
        try
        {
            foreach (var connection in open) Assert.True(await connection.MoveNextAsync());
            await using var extra = streams.Read("owner", CancellationToken.None).GetAsyncEnumerator();
            Assert.False(await extra.MoveNextAsync());
            await open[0].DisposeAsync();
            await using var replacement = streams.Read("owner", CancellationToken.None).GetAsyncEnumerator();
            Assert.True(await replacement.MoveNextAsync());
        }
        finally
        {
            foreach (var connection in open) await connection.DisposeAsync();
        }

        Assert.Equal("no_subscriber", streams.Publish("owner", new(Guid.NewGuid(), "test.update", new { })));
    }
}
