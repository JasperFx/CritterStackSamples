using OrderChainWithGrpc.Contracts;
using Wolverine;

namespace OrderChainWithGrpc.OrderServer;

/// <summary>
///     The whole point of the sample. <see cref="IInventoryService" /> is a method parameter because Program.cs
///     registered it with <c>AddWolverineGrpcClient&lt;IInventoryService&gt;()</c>, and the handler calls it like
///     any other collaborator: no <c>GrpcChannel</c>, no <c>Metadata</c>, no <c>CallOptions</c>, no
///     interceptors. Wolverine's client-side propagation interceptor reads this handler's message context and
///     stamps its envelope identifiers on the outgoing call.
/// </summary>
public static class PlaceOrderHandler
{
    public static async Task<OrderAccepted> Handle(
        PlaceOrder cmd,
        IInventoryService inventory,
        IMessageContext context,
        CancellationToken cancellationToken)
    {
        // A KeyNotFoundException thrown downstream comes back out of this call as a KeyNotFoundException.
        // Not catching it here lets Wolverine map it to NotFound again for this server's own caller
        var confirmed = await inventory.Reserve(
            new ReserveStock { Sku = cmd.Sku, Quantity = cmd.Quantity },
            cancellationToken);

        return new OrderAccepted
        {
            ReservationId = confirmed.ReservationId,
            CorrelationIdAtOrderServer = context.CorrelationId ?? string.Empty,
            CorrelationIdAtInventoryServer = confirmed.CorrelationIdFromUpstream,
            TenantIdAtInventoryServer = confirmed.TenantIdFromUpstream
        };
    }
}
