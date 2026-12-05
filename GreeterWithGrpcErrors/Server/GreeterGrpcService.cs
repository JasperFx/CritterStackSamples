using GreeterWithGrpcErrors.Messages;
using ProtoBuf.Grpc;
using Wolverine;
using Wolverine.Grpc;

namespace GreeterWithGrpcErrors.Server;

/// <summary>
///     A hand-written code-first service: each RPC is a one-line forward to the Wolverine bus, so validation
///     middleware and exception mapping apply exactly as they would to any other message. The
///     <c>GrpcService</c> suffix is how <c>MapWolverineGrpcServices()</c> finds it.
/// </summary>
public class GreeterGrpcService(IMessageBus bus) : WolverineGrpcServiceBase(bus), IGreeterService
{
    public Task<GreetReply> Greet(GreetRequest request, CallContext context = default)
        => Bus.InvokeAsync<GreetReply>(request, context.CancellationToken);

    public Task<FarewellReply> Farewell(FarewellRequest request, CallContext context = default)
        => Bus.InvokeAsync<FarewellReply>(request, context.CancellationToken);
}
