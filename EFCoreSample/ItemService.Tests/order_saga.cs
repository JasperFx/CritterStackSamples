using Alba;
using ItemService.Orders;
using Microsoft.Extensions.Logging.Abstractions;
using Wolverine.Tracking;

namespace ItemService.Tests;

public class order_saga(AppFixture fixture) : ItemServiceContext(fixture)
{
    private Task<ITrackedSession> Place(PlaceOrder order)
        => Host.ExecuteAndWaitAsync(async () =>
        {
            await Host.Scenario(x =>
            {
                x.Post.Json(order).ToUrl("/orders");
                x.StatusCodeShouldBe(204);
            });
        });

    [Fact]
    public async Task an_order_within_the_credit_limit_is_approved()
    {
        var orderId = Guid.NewGuid().ToString();
        var tracked = await Place(new PlaceOrder(orderId, "customer-1", 250m));

        tracked.Executed.SingleMessage<CreditReserved>().OrderId.ShouldBe(orderId);
        tracked.Executed.SingleMessage<OrderApproved>().OrderId.ShouldBe(orderId);

        // The saga marked itself completed, so EF Core deleted it
        (await Load<OrdersDbContext, Order>(orderId)).ShouldBeNull();
    }

    [Fact]
    public async Task an_order_over_the_credit_limit_is_rejected()
    {
        var orderId = Guid.NewGuid().ToString();
        var tracked = await Place(new PlaceOrder(orderId, "customer-2", 5000m));

        tracked.Executed.SingleMessage<CreditLimitExceeded>().OrderId.ShouldBe(orderId);
        tracked.Executed.SingleMessage<OrderRejected>().OrderId.ShouldBe(orderId);
        tracked.Executed.MessagesOf<OrderApproved>().ShouldBeEmpty();

        (await Load<OrdersDbContext, Order>(orderId)).ShouldBeNull();
    }

    [Fact]
    public void the_saga_steps_are_plain_methods()
    {
        // No host needed to check what a step decides
        var order = new Order();
        var messages = order.Start(new OrderPlaced("order-1", "customer-3", 10m), NullLogger.Instance);

        order.Id.ShouldBe("order-1");
        order.OrderStatus.ShouldBe(OrderStatus.Pending);
        messages.ShouldBe([new ReserveCredit("order-1", "customer-3", 10m)]);

        order.Handle(new CreditReserved("order-1", "customer-3"), NullLogger.Instance)
            .ShouldBe([new ApproveOrder("order-1", "customer-3")]);
        order.OrderStatus.ShouldBe(OrderStatus.CreditReserved);
    }
}
