using PingPongWithGrpcStreaming.Messages;
using ProtoBuf.Grpc;
using Wolverine;
using Wolverine.Grpc;

namespace PingPongWithGrpcStreaming.Ponger;

/// <summary>
///     Forwards the server-streaming call to <c>IMessageBus.StreamAsync&lt;T&gt;</c>, which runs
///     <see cref="PingStreamHandler" /> and hands back its items as they're yielded.
/// </summary>
public class PingStreamGrpcService(IMessageBus bus) : WolverineGrpcServiceBase(bus), IPingStreamService
{
    public IAsyncEnumerable<PongReply> PingStream(PingStreamRequest request, CallContext context = default)
        => Bus.StreamAsync<PongReply>(request, context.CancellationToken);
}
