using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Http.Marten;
using Wolverine.Marten;

namespace NativeAotOrders.Orders;

/// <summary>Cascaded from the ship endpoint, handled on a durable local queue</summary>
public record NotifyCustomer(Guid OrderId, string Customer);

public record ShipmentNotice(Guid Id, string Customer);

public static class ShipOrderEndpoint
{
    public static ProblemDetails Validate(Order order) =>
        order.Shipped
            ? new ProblemDetails { Status = 409, Detail = "The order has already shipped" }
            : WolverineContinue.NoProblems;

    [WolverinePost("/orders/{id}/ship")]
    public static (AcceptResponse, Events, OutgoingMessages) Post([WriteAggregate] Order order) =>
    (
        new AcceptResponse($"/orders/{order.Id}"),
        [new OrderShipped(order.Id)],
        [new NotifyCustomer(order.Id, order.Customer)]
    );
}

public static class NotifyCustomerHandler
{
    public static IMartenOp Handle(NotifyCustomer message) =>
        MartenOps.Store(new ShipmentNotice(message.OrderId, message.Customer));
}
