using System.Runtime.CompilerServices;
using GreeterProtoFirstGrpc.Messages;

namespace GreeterProtoFirstGrpc.Server;

/// <summary>
///     Ordinary Wolverine handlers for the proto-generated messages. Nothing here knows about gRPC: the
///     generated service does the protocol work, and Wolverine's exception interceptor turns anything thrown
///     here into a gRPC status code.
/// </summary>
public static class GreeterHandler
{
    public static HelloReply Handle(HelloRequest request)
        => new() { Message = $"Hello, {request.Name}" };

    public static GoodbyeReply Handle(GoodbyeRequest request)
        => new() { Message = $"Goodbye, {request.Name}" };

    // Server streaming
    public static async IAsyncEnumerable<HelloReply> Handle(
        StreamGreetingsRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        for (var i = 0; i < request.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return new HelloReply { Message = $"Hello, {request.Name} [{i}]" };
            await Task.Yield();
        }
    }

    // Client streaming: the generated service adapts the RPC's request stream to an
    // IAsyncEnumerable<HelloRequest> and forwards it with IMessageBus.StreamAsync, so this handler folds
    // N requests into one reply
    public static async Task<GreetingSummary> Handle(
        IAsyncEnumerable<HelloRequest> requests,
        CancellationToken cancellationToken)
    {
        var names = new List<string>();
        await foreach (var request in requests.WithCancellation(cancellationToken))
        {
            names.Add(request.Name);
        }

        return new GreetingSummary
        {
            Count = names.Count,
            Message = names.Count == 0 ? "Hello, nobody" : $"Hello, {string.Join(" & ", names)}"
        };
    }

    // Throws an ordinary .NET exception, never an RpcException. Wolverine's interceptor maps each one to the
    // canonical gRPC status code (Google AIP-193): ArgumentException is InvalidArgument, KeyNotFoundException
    // is NotFound, and so on
    public static FaultReply Handle(FaultRequest request) => throw (request.Kind switch
    {
        "argument" => new ArgumentException("bad argument"),
        "key" => new KeyNotFoundException("missing key"),
        "file" => new FileNotFoundException("no file"),
        "unauthorized" => new UnauthorizedAccessException("denied"),
        "invalid" => new InvalidOperationException("bad state"),
        "notimpl" => new NotImplementedException("not yet"),
        "timeout" => new TimeoutException("too slow"),
        _ => new Exception("generic")
    });
}
