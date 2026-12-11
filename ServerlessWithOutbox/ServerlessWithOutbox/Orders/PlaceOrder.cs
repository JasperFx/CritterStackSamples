using Marten;
using Wolverine.Http;
using Wolverine.Persistence;

namespace ServerlessWithOutbox.Orders;

public record PlaceOrder(string Sku, int Quantity);

/// <summary>Published to the Pub/Sub topic "orders"</summary>
public record OrderPlaced(Guid OrderId, string Sku, int Quantity);

public static class PlaceOrderEndpoint
{
    public static IEnumerable<string> Validate(PlaceOrder command)
    {
        if (string.IsNullOrWhiteSpace(command.Sku)) yield return "Sku is required";
        if (command.Quantity <= 0) yield return "Quantity must be more than zero";
    }

    #region sample_serverless_outbox_endpoint

    // The Order document and the OrderPlaced outbox row commit in one transaction. Wolverine then sends
    // OrderPlaced to Pub/Sub before the 201 goes back. If that send fails, or the instance is frozen first,
    // the row is still there and the next durability pass sends it
    [WolverinePost("/orders")]
    public static (CreationResponse<Guid>, OrderPlaced) Post(PlaceOrder command, IDocumentSession session)
    {
        var order = new Order { Id = Guid.CreateVersion7(), Sku = command.Sku, Quantity = command.Quantity };
        session.Store(order);

        return (
            new CreationResponse<Guid>($"/orders/{order.Id}", order.Id),
            new OrderPlaced(order.Id, order.Sku, order.Quantity));
    }

    #endregion
}

// In its own class: a Validate method applies to every endpoint in the class it is in
public static class GetOrderEndpoint
{
    [WolverineGet("/orders/{id}")]
    public static Order Get([Entity] Order order) => order;
}
