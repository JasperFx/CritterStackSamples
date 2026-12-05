using GreeterCodeFirstGrpc.Messages;
using ProtoBuf.Grpc.Client;

namespace GreeterCodeFirstGrpc.Tests;

[Collection(nameof(AppCollection))]
public class GreeterTests(AppFixture fixture)
{
    // The same proxy the console client builds from the shared interface
    private readonly IGreeterCodeFirstService _greeter = fixture.Channel.CreateGrpcService<IGreeterCodeFirstService>();

    [Fact]
    public async Task unary_call_reaches_the_handler()
    {
        var reply = await _greeter.Greet(new GreetRequest { Name = "Erik" });

        reply.Message.ShouldBe("Hello, Erik!");
    }

    [Fact]
    public async Task server_streaming_yields_one_reply_per_item()
    {
        var messages = new List<string>();
        await foreach (var reply in _greeter.StreamGreetings(new StreamGreetingsRequest { Name = "Erik", Count = 3 }))
        {
            messages.Add(reply.Message);
        }

        messages.ShouldBe(["Hello, Erik [1 of 3]", "Hello, Erik [2 of 3]", "Hello, Erik [3 of 3]"]);
    }

    [Fact]
    public async Task client_streaming_folds_the_inbound_stream_into_one_reply()
    {
        var summary = await _greeter.CollectGreetings(Names("Erik", "Ripley", "Newt"));

        summary.Count.ShouldBe(3);
        summary.Message.ShouldBe("Hello, Erik & Ripley & Newt");
    }

    [Fact]
    public async Task client_streaming_an_empty_stream()
    {
        var summary = await _greeter.CollectGreetings(Names());

        summary.Count.ShouldBe(0);
        summary.Message.ShouldBe("Hello, nobody");
    }

    private static async IAsyncEnumerable<GreetRequest> Names(params string[] names)
    {
        foreach (var name in names)
        {
            yield return new GreetRequest { Name = name };
            await Task.Yield();
        }
    }
}
