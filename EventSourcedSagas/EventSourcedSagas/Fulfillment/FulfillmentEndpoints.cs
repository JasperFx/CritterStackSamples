using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace EventSourcedSagas.Fulfillment;

public record Payment(decimal Amount);

public record Shipment(string TrackingNumber);

public record Cancellation(string Reason);

// Starting, signalling and reading an order fulfillment over HTTP. Each POST answers 202 Accepted and hands the saga its
// message through the outbox, so the message goes out only if the request commits
public static class FulfillmentEndpoints
{
    [WolverinePost("/fulfillments")]
    public static (AcceptResponse, StartOrderFulfillment) Start(StartOrderFulfillment command)
        => (new AcceptResponse($"/fulfillments/{command.OrderFulfillmentId}"), command);

    [WolverinePost("/fulfillments/{id}/payments")]
    public static (AcceptResponse, PaymentReceived) Pay(Guid id, Payment payment)
        => (new AcceptResponse($"/fulfillments/{id}"), new PaymentReceived(id, payment.Amount));

    [WolverinePost("/fulfillments/{id}/shipment")]
    public static (AcceptResponse, CarrierConfirmedShipment) Ship(Guid id, Shipment shipment)
        => (new AcceptResponse($"/fulfillments/{id}"), new CarrierConfirmedShipment(id, shipment.TrackingNumber));

    [WolverinePost("/fulfillments/{id}/cancel")]
    public static (AcceptResponse, CancelOrderFulfillment) Cancel(Guid id, Cancellation cancellation)
        => (new AcceptResponse($"/fulfillments/{id}"), new CancelOrderFulfillment(id, cancellation.Reason));

    // The saga is an aggregate of its own stream, so reading it is the store's FetchLatest: a 404 when there is none
    [WolverineGet("/fulfillments/{id}")]
    public static OrderFulfillment Get([ReadModel] OrderFulfillment fulfillment) => fulfillment;
}
