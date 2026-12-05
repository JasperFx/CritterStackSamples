using PingPongWithGrpc.Messages;
using ProtoBuf.Grpc;
using Wolverine;
using Wolverine.Grpc;

namespace PingPongWithGrpc.Ponger;

/// <summary>
///     The gRPC service is a one-line forward to the Wolverine bus; the work is in <see cref="PingHandler" />.
///     <see cref="WolverineGrpcServiceBase" /> supplies the <c>Bus</c>, and the <c>GrpcService</c> suffix is how
///     <c>MapWolverineGrpcServices()</c> finds the class.
/// </summary>
public class PingGrpcService(IMessageBus bus) : WolverineGrpcServiceBase(bus), IPingService
{
    public Task<PongReply> Ping(PingRequest request, CallContext context = default)
        => Bus.InvokeAsync<PongReply>(request, context.CancellationToken);
}
