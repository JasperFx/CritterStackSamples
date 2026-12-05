using Microsoft.Extensions.DependencyInjection;
using PingPongWithGrpc.Messages;
using PingPongWithGrpc.Ponger;
using ProtoBuf.Grpc.Client;
using Wolverine.Tracking;

namespace PingPongWithGrpc.Tests;

[Collection(nameof(AppCollection))]
public class PingTests(AppFixture fixture)
{
    private readonly IPingService _pinger = fixture.Channel.CreateGrpcService<IPingService>();

    [Fact]
    public async Task ping_comes_back_as_a_pong()
    {
        var reply = await _pinger.Ping(new PingRequest { Message = "ping 1" });

        reply.Echo.ShouldBe("ping 1");
    }

    [Fact]
    public async Task every_rpc_runs_the_wolverine_handler()
    {
        var tracker = fixture.Host.Services.GetRequiredService<PingTracker>();
        var before = tracker.Count;

        var first = await _pinger.Ping(new PingRequest { Message = "one" });
        var second = await _pinger.Ping(new PingRequest { Message = "two" });

        first.HandledCount.ShouldBe(before + 1);
        second.HandledCount.ShouldBe(before + 2);
    }

    [Fact]
    public async Task the_rpc_shows_up_in_wolverine_message_tracking()
    {
        // A tracked session sees the PingRequest go through Wolverine's handler pipeline, the same way it
        // would see a message from a queue
        var session = await fixture.Host.ExecuteAndWaitAsync(async _ =>
        {
            await _pinger.Ping(new PingRequest { Message = "tracked" });
        });

        session.Executed.SingleMessage<PingRequest>().Message.ShouldBe("tracked");
    }

    [Fact]
    public void the_handler_is_a_plain_function()
    {
        // No host, no gRPC
        var tracker = new PingTracker();

        var reply = PingHandler.Handle(new PingRequest { Message = "hi" }, tracker);

        reply.Echo.ShouldBe("hi");
        reply.HandledCount.ShouldBe(1);
    }
}
