using System.Collections.Concurrent;
using JasperFx.Core;
using Messages;
using Wolverine;
using Wolverine.Http;

namespace RetailClient.Shopping;

// What the shop knows about its orders. In memory: this client has no database
public class OrderBoard
{
    private readonly ConcurrentDictionary<string, OrderStatus> _orders = new();

    public void Accepted(string orderId, string customerId, decimal amount)
        // The outcome can beat the reply here, so don't overwrite it
        => _orders.TryAdd(orderId, new OrderStatus(orderId, customerId, amount, "Accepted", null));

    public void Decided(string orderId, string status, string? reason = null)
        => _orders.AddOrUpdate(orderId,
            id => new OrderStatus(id, "", 0, status, reason),
            (_, current) => current with { Status = status, Reason = reason });

    public OrderStatus? Find(string orderId) => _orders.GetValueOrDefault(orderId);
}

public record OrderStatus(string OrderId, string CustomerId, decimal Amount, string Status, string? Reason);

public record OrderRequest(string CustomerId, decimal Amount);

public static class OrderEndpoints
{
    // Request/reply with the Orders service over RabbitMQ: send PlaceOrder and wait for its OrderAccepted.
    // This is the one place the sample injects IMessageBus, because waiting on a reply from another
    // service is exactly what it is for
    [WolverinePost("/orders")]
    public static async Task<OrderAccepted> Post(OrderRequest request, IMessageBus bus, OrderBoard board)
    {
        var orderId = Guid.NewGuid().ToString();

        var accepted = await bus.InvokeAsync<OrderAccepted>(
            new PlaceOrder(orderId, request.CustomerId, request.Amount), timeout: 30.Seconds());

        board.Accepted(orderId, request.CustomerId, request.Amount);
        return accepted;
    }

    [WolverineGet("/orders/{orderId}")]
    public static IResult Get(string orderId, OrderBoard board)
        => board.Find(orderId) is { } status ? Results.Ok(status) : Results.NotFound();
}

// The Orders service's decisions, from the order-management.order-outcomes exchange
public static class OrderOutcomeHandler
{
    public static void Handle(OrderApproved approved, OrderBoard board, ILogger<OrderBoard> logger)
    {
        logger.LogInformation("Order {OrderId} was approved", approved.OrderId);
        board.Decided(approved.OrderId, "Approved");
    }

    public static void Handle(OrderRejected rejected, OrderBoard board, ILogger<OrderBoard> logger)
    {
        logger.LogInformation("Order {OrderId} was rejected: {Reason}", rejected.OrderId, rejected.Reason);
        board.Decided(rejected.OrderId, "Rejected", rejected.Reason);
    }
}
