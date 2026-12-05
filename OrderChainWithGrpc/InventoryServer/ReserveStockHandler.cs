using OrderChainWithGrpc.Contracts;
using Wolverine;

namespace OrderChainWithGrpc.InventoryServer;

/// <summary>
///     Reserves stock, or refuses with a plain <see cref="KeyNotFoundException" /> for a SKU it doesn't carry.
///     <para>
///         Nothing in this process set the <see cref="IMessageContext.CorrelationId" /> or
///         <see cref="IMessageContext.TenantId" /> read below. Wolverine's server-side propagation interceptor
///         unpacked them from the call's metadata, where the OrderServer's typed client put them, before the
///         handler ran. The parent id is a different mechanism: OpenTelemetry's <c>traceparent</c> header.
///     </para>
/// </summary>
public static class ReserveStockHandler
{
    public static ReservationConfirmed Handle(ReserveStock cmd, IMessageContext context)
    {
        if (string.Equals(cmd.Sku, "UNKNOWN", StringComparison.OrdinalIgnoreCase))
        {
            // No gRPC vocabulary here. Wolverine maps this to StatusCode.NotFound on the wire, and the
            // OrderServer's typed client turns that back into a KeyNotFoundException at its call site
            throw new KeyNotFoundException($"SKU '{cmd.Sku}' is not stocked");
        }

        return new ReservationConfirmed
        {
            ReservationId = Guid.NewGuid().ToString("N"),
            CorrelationIdFromUpstream = context.CorrelationId ?? string.Empty,
            TenantIdFromUpstream = context.TenantId ?? string.Empty,
            ParentIdFromUpstream = context.Envelope?.ParentId ?? string.Empty
        };
    }
}
