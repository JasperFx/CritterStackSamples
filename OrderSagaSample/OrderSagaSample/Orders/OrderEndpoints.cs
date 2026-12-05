using Wolverine.Http;
using Wolverine.Persistence;

namespace OrderSagaSample.Orders;

public static class OrderEndpoints
{
    // Start an order. The endpoint doesn't build the saga itself: it cascades a StartOrder, which
    // goes out through the outbox when the request finishes, and Order.Start() handles it
    [WolverinePost("/orders")]
    public static (AcceptResponse, StartOrder) Post(StartOrder command)
        => (new AcceptResponse($"/orders/{command.OrderId}"), command);

    // Complete it. An order that already timed out (or never existed) lands in Order.NotFound()
    [WolverinePost("/orders/{id}/complete")]
    public static (AcceptResponse, CompleteOrder) Complete(string id)
        => (new AcceptResponse($"/orders/{id}"), new CompleteOrder(id));

    // The saga is a Marten document, so reading its state is a load by id. A completed saga is
    // deleted, so a finished or timed out order is a 404
    [WolverineGet("/orders/{id}")]
    public static Order Get([Entity] Order order) => order;

    // Every order that is still in flight
    [WolverineGet("/orders")]
    public static IReadOnlyList<Order> GetAll([All] IReadOnlyList<Order> orders) => orders;
}
