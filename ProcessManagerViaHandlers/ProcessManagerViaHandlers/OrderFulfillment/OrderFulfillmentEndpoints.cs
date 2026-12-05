using Wolverine.Http;
using Wolverine.Marten;

namespace ProcessManagerViaHandlers.OrderFulfillment;

/// <summary>
/// A thin HTTP surface so you can drive the process with curl. The documentation focuses on the handlers,
/// not the transport: in a real system the payment, warehouse and shipping events arrive from other
/// services over a message broker, and land on exactly the same handlers.
/// </summary>
public static class OrderFulfillmentEndpoints
{
    // Start a process. The command cascades to StartOrderFulfillmentHandler through the outbox
    [WolverinePost("/orders/start")]
    public static (AcceptResponse, StartOrderFulfillment) Start(StartOrderFulfillment command)
        => (new AcceptResponse($"/orders/{command.OrderFulfillmentStateId}"), command);

    // Stand-ins for the other services, so the whole process can be played over HTTP. [EmptyResponse]
    // makes the return value a cascading message rather than the response body
    [WolverinePost("/orders/{id}/payment"), EmptyResponse]
    public static PaymentConfirmed Pay(Guid id, decimal amount) => new(id, amount);

    [WolverinePost("/orders/{id}/reservation"), EmptyResponse]
    public static ItemsReserved Reserve(Guid id) => new(id, Guid.NewGuid());

    [WolverinePost("/orders/{id}/shipment"), EmptyResponse]
    public static ShipmentConfirmed Ship(Guid id, string trackingNumber) => new(id, trackingNumber);

    [WolverinePost("/orders/{id}/cancel"), EmptyResponse]
    public static CancelOrderFulfillment Cancel(Guid id, string reason) => new(id, reason);

    // The process state, read from its stream (the inline snapshot)
    [WolverineGet("/orders/{id}")]
    public static OrderFulfillmentState Get([ReadAggregate] OrderFulfillmentState state) => state;
}
