using OrderChainWithGrpc.Contracts;
using ProtoBuf.Grpc;
using Wolverine;
using Wolverine.Grpc;

namespace OrderChainWithGrpc.InventoryServer;

/// <summary>
///     The downstream service, a one-line forward to the bus. The <c>GrpcService</c> suffix is how
///     <c>MapWolverineGrpcServices()</c> finds it.
/// </summary>
public class InventoryGrpcService(IMessageBus bus) : WolverineGrpcServiceBase(bus), IInventoryService
{
    public Task<ReservationConfirmed> Reserve(ReserveStock cmd, CallContext context = default)
        => Bus.InvokeAsync<ReservationConfirmed>(cmd, context.CancellationToken);
}
