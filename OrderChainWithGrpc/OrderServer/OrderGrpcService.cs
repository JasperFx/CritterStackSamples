using OrderChainWithGrpc.Contracts;
using ProtoBuf.Grpc;
using Wolverine;
using Wolverine.Grpc;

namespace OrderChainWithGrpc.OrderServer;

/// <summary>
///     The upstream service, the same one-line forward as every other Wolverine code-first service. The call to
///     the InventoryServer happens in <see cref="PlaceOrderHandler" />, not here.
/// </summary>
public class OrderGrpcService(IMessageBus bus) : WolverineGrpcServiceBase(bus), IOrderService
{
    public Task<OrderAccepted> PlaceOrder(PlaceOrder cmd, CallContext context = default)
        => Bus.InvokeAsync<OrderAccepted>(cmd, context.CancellationToken);
}
