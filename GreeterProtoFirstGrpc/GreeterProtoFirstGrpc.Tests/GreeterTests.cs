using GreeterProtoFirstGrpc.Messages;
using Grpc.Core;

namespace GreeterProtoFirstGrpc.Tests;

[Collection(nameof(AppCollection))]
public class GreeterTests(AppFixture fixture)
{
    // The client Grpc.Tools generated from greeter.proto, the same one the console client uses
    private readonly Greeter.GreeterClient _client = new(fixture.Channel);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task unary_calls_reach_the_handlers()
    {
        (await _client.SayHelloAsync(new HelloRequest { Name = "Erik" }, cancellationToken: Ct)).Message.ShouldBe("Hello, Erik");
        (await _client.SayGoodbyeAsync(new GoodbyeRequest { Name = "Erik" }, cancellationToken: Ct)).Message.ShouldBe("Goodbye, Erik");
    }

    [Fact]
    public async Task server_streaming_yields_one_reply_per_item()
    {
        using var call = _client.StreamGreetings(new StreamGreetingsRequest { Name = "Erik", Count = 3 }, cancellationToken: Ct);

        var messages = new List<string>();
        await foreach (var reply in call.ResponseStream.ReadAllAsync(Ct))
        {
            messages.Add(reply.Message);
        }

        messages.ShouldBe(["Hello, Erik [0]", "Hello, Erik [1]", "Hello, Erik [2]"]);
    }

    [Fact]
    public async Task client_streaming_folds_the_request_stream_into_one_reply()
    {
        using var call = _client.CollectGreetings(cancellationToken: Ct);
        foreach (var name in new[] { "Erik", "Ripley", "Newt" })
        {
            await call.RequestStream.WriteAsync(new HelloRequest { Name = name }, Ct);
        }

        await call.RequestStream.CompleteAsync();
        var summary = await call;

        summary.Count.ShouldBe(3);
        summary.Message.ShouldBe("Hello, Erik & Ripley & Newt");
    }

    // Each kind of exception the handler throws, and the status code the client sees for it
    [Theory]
    [InlineData("argument", StatusCode.InvalidArgument)]
    [InlineData("key", StatusCode.NotFound)]
    [InlineData("file", StatusCode.NotFound)]
    [InlineData("unauthorized", StatusCode.PermissionDenied)]
    [InlineData("invalid", StatusCode.FailedPrecondition)]
    [InlineData("notimpl", StatusCode.Unimplemented)]
    [InlineData("timeout", StatusCode.DeadlineExceeded)]
    [InlineData("anything else", StatusCode.Internal)]
    public async Task handler_exceptions_become_grpc_status_codes(string kind, StatusCode expected)
    {
        var ex = await Should.ThrowAsync<RpcException>(async () =>
            await _client.FaultAsync(new FaultRequest { Kind = kind }, cancellationToken: Ct));

        ex.StatusCode.ShouldBe(expected);
    }

    [Fact]
    public async Task the_exception_message_travels_as_the_status_detail()
    {
        var ex = await Should.ThrowAsync<RpcException>(async () =>
            await _client.FaultAsync(new FaultRequest { Kind = "key" }, cancellationToken: Ct));

        ex.Status.Detail.ShouldBe("missing key");
    }
}
