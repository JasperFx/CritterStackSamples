using Wolverine.Persistence;

namespace ServerlessWithOutbox.Orders;

/// <summary>A message this application handles itself. There are no local queues in a function</summary>
public record AuditOrder(Guid OrderId);

public static class OrderPlacedHandler
{
    #region sample_serverless_push_handler

    // Runs inside the push request: Pub/Sub POSTs the message to /pubsub/push and reads the status code as
    // the acknowledgement. AuditOrder is handled by this same application, so it is written to the durable
    // inbox in this handler's transaction and runs at the next durability pass, not here
    public static (IStorageAction<Order>, AuditOrder) Handle(OrderPlaced message, [Entity] Order order)
    {
        order.Confirmed = true;
        return (Storage.Update(order), new AuditOrder(order.Id));
    }

    #endregion
}

public static class AuditOrderHandler
{
    public static IStorageAction<Order> Handle(AuditOrder message, [Entity] Order order)
    {
        order.Audited = true;
        return Storage.Update(order);
    }
}
