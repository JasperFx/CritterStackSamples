using Grpc.Core;
using PingPongWithGrpcStreaming.Messages;
using PingPongWithGrpcStreaming.Ponger;
using ProtoBuf.Grpc.Client;
using Wolverine;

namespace PingPongWithGrpcStreaming.Tests;

[Collection(nameof(AppCollection))]
public class PingStreamTests(AppFixture fixture)
{
    private readonly IPingStreamService _pinger = fixture.Channel.CreateGrpcService<IPingStreamService>();

    [Fact]
    public async Task the_stream_yields_one_pong_per_requested_item()
    {
        var replies = new List<PongReply>();
        await foreach (var reply in _pinger.PingStream(new PingStreamRequest { Message = "round-0", Count = 5 }))
        {
            replies.Add(reply);
        }

        replies.Select(x => x.Echo).ShouldBe(["round-0:0", "round-0:1", "round-0:2", "round-0:3", "round-0:4"]);

        // Each item was counted as it was produced, one after the other
        var counts = replies.Select(x => x.HandledCount).ToArray();
        for (var i = 1; i < counts.Length; i++)
        {
            counts[i].ShouldBe(counts[i - 1] + 1);
        }
    }

    [Fact]
    public async Task an_empty_stream_completes_cleanly()
    {
        var count = 0;
        await foreach (var _ in _pinger.PingStream(new PingStreamRequest { Message = "nothing", Count = 0 }))
        {
            count++;
        }

        count.ShouldBe(0);
    }

    [Fact]
    public async Task the_client_can_stop_reading_part_way()
    {
        using var cts = new CancellationTokenSource();
        var received = new List<string>();

        var ex = await Should.ThrowAsync<RpcException>(async () =>
        {
            await foreach (var reply in _pinger.PingStream(
                               new PingStreamRequest { Message = "long", Count = 10_000 }, cts.Token))
            {
                received.Add(reply.Echo);
                if (received.Count == 3) await cts.CancelAsync();
            }
        });

        ex.StatusCode.ShouldBe(StatusCode.Cancelled);
        received.Count.ShouldBeGreaterThanOrEqualTo(3);
        received.Count.ShouldBeLessThan(10_000);
    }

    [Fact]
    public async Task the_same_handler_streams_in_process_without_grpc()
    {
        var bus = fixture.Host.MessageBus();

        var echoes = new List<string>();
        await foreach (var reply in bus.StreamAsync<PongReply>(new PingStreamRequest { Message = "local", Count = 2 }, TestContext.Current.CancellationToken))
        {
            echoes.Add(reply.Echo);
        }

        echoes.ShouldBe(["local:0", "local:1"]);
    }
}
