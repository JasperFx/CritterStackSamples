using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence;
using Order = SagaFaults.Orders.Compensation.Order;

namespace SagaFaults.Orders;

public record Payment(decimal Amount);

public record OrderStatus(Guid OrderId, string Sku, bool InventoryReserved, bool Paid, SagaStatus Status,
    string[] CompensatedFailures);

public static class OrderEndpoints
{
    // Start the saga. The PlaceOrder goes out through the outbox when the request commits
    [WolverinePost("/orders")]
    public static (AcceptResponse, PlaceOrder) Place(PlaceOrder command)
        => (new AcceptResponse($"/orders/{command.OrderId}"), command);

    [WolverinePost("/orders/{orderId}/payments")]
    public static (AcceptResponse, PaymentReceived) Pay(Guid orderId, Payment payment)
        => (new AcceptResponse($"/orders/{orderId}"), new PaymentReceived(orderId, payment.Amount));

    // The compensating Order, its status and what it compensated. The saga is a Marten document, so this is a load by id
    [WolverineGet("/orders/{id}")]
    public static OrderStatus Get([Entity] Order order)
        => new(order.Id, order.Sku, order.InventoryReserved, order.Paid, order.Status,
            order.CompensationLog.Select(x => x.ExceptionType).ToArray());
}
