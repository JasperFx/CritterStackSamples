using System.Runtime.CompilerServices;
using GreeterCodeFirstGrpc.Messages;

namespace GreeterCodeFirstGrpc.Server;

/// <summary>
///     Plain Wolverine handlers: no base class, nothing from gRPC. Wolverine finds them by convention, and the
///     generated <c>GreeterCodeFirstServiceGrpcHandler</c> forwards each RPC to them through
///     <c>IMessageBus.InvokeAsync</c> or <c>IMessageBus.StreamAsync</c>. The same handlers would serve a
///     message off a queue or an HTTP endpoint unchanged.
/// </summary>
public static class GreeterHandler
{
    // Unary: one request, one reply
    public static GreetReply Handle(GreetRequest request)
        => new() { Message = $"Hello, {request.Name}!" };

    // Server streaming: yield as many replies as the request asks for. The cancellation token is the
    // caller's, so a client that hangs up stops the loop
    public static async IAsyncEnumerable<GreetReply> Handle(
        StreamGreetingsRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        for (var i = 1; i <= request.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return new GreetReply { Message = $"Hello, {request.Name} [{i} of {request.Count}]" };
            await Task.Yield();
        }
    }

    // Client streaming: protobuf-net.Grpc hands the generated service the inbound stream as an
    // IAsyncEnumerable<GreetRequest>, which it passes straight to IMessageBus.StreamAsync, so this
    // handler folds N requests into one reply
    public static async Task<GreetingSummary> Handle(
        IAsyncEnumerable<GreetRequest> requests,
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
}
