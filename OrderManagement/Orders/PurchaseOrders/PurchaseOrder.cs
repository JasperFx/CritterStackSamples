using Messages;
using Wolverine;
using Wolverine.Http;
using Wolverine.Marten;

namespace Orders.PurchaseOrders;

// The order itself, event sourced: placed, then approved or rejected
public class PurchaseOrder
{
    public string Id { get; set; } = "";
    public string CustomerId { get; set; } = "";
    public decimal Amount { get; set; }
    public string Status { get; set; } = "Placed";
    public string? RejectionReason { get; set; }

    public static PurchaseOrder Create(OrderPlaced placed)
        => new() { Id = placed.OrderId, CustomerId = placed.CustomerId, Amount = placed.Amount };

    public void Apply(OrderApproved _) => Status = "Approved";

    public void Apply(OrderRejected rejected)
    {
        Status = "Rejected";
        RejectionReason = rejected.Reason;
    }
}

// The saga's decisions, carried out on the order
public record ApproveOrder(string OrderId);

public record RejectOrder(string OrderId, string Reason);

public static class PlaceOrderHandler
{
    // Start the order's stream with OrderPlaced, publish OrderPlaced to the exchange, and reply to the
    // client. All three happen when the transaction commits, or none do
    public static (OrderAccepted, IStartStream, OrderPlaced) Handle(PlaceOrder command)
    {
        var placed = new OrderPlaced(command.OrderId, command.CustomerId, command.Amount);

        return (
            new OrderAccepted(command.OrderId),
            MartenOps.StartStream<PurchaseOrder>(command.OrderId, placed),
            placed);
    }
}

public static class ApproveOrderHandler
{
    // The event goes on the order's stream (Events), and out to the other services (OutgoingMessages)
    public static (Events, OutgoingMessages) Handle(
        ApproveOrder command,
        [WriteAggregate(nameof(ApproveOrder.OrderId))] PurchaseOrder order)
    {
        if (order.Status != "Placed") return ([], []);

        var approved = new OrderApproved(order.Id);
        return ([approved], [approved]);
    }
}

public static class RejectOrderHandler
{
    public static (Events, OutgoingMessages) Handle(
        RejectOrder command,
        [WriteAggregate(nameof(RejectOrder.OrderId))] PurchaseOrder order)
    {
        if (order.Status != "Placed") return ([], []);

        var rejected = new OrderRejected(order.Id, command.Reason);
        return ([rejected], [rejected]);
    }
}

public static class PurchaseOrderEndpoints
{
    // The route value is {id} (or {purchaseOrderId}) so [ReadAggregate] finds the stream id by convention.
    // Any other name needs [ReadAggregate("thatName")]; get it wrong and the startup error lists the names it tried
    [WolverineGet("/orders/{id}")]
    public static PurchaseOrder Get([ReadAggregate] PurchaseOrder order) => order;
}
