using Akka.Actor;
using AkkaWorkflows.OrderApproval;

namespace AkkaWorkflows.Tests;

// The Wolverine sample's OrderApprovalTests, through Akka.NET's TestKit
public class OrderApprovalTests : WorkflowTestKit
{
    private readonly Storefront _store = new();
    private readonly IActorRef _orders;

    public OrderApprovalTests() => _orders = Orders.Start(Sys, _store);

    private string stockedItem(int quantity = 10)
    {
        var item = $"item-{Guid.NewGuid():N}";
        _store.Stock(item, quantity);
        return item;
    }

    private Task reaches(Guid id, OrderStatus expected)
        => Eventually(async () => (await StateOf<OrderStatus>(_orders, id)).ShouldBe(expected));

    private Task reachesStage(Guid id, string stage)
        => Eventually(async () => (await StateOf<OrderStatus>(_orders, id)).Stage.ShouldBe(stage));

    [Fact]
    public async Task a_small_order_needs_no_approval()
    {
        var item = stockedItem();
        var id = Guid.NewGuid();

        _orders.Tell(new PlaceOrder(id, item, 2, 300m));

        await reaches(id, new OrderStatus(id, "Completed", true));
        await Eventually(() => _store.NotificationsFor(id).Last().ShouldBe($"Order {id} has completed!"));
        _store.StockOf(item).ShouldBe(8);
    }

    [Fact]
    public async Task a_big_order_waits_for_the_manager_then_carries_on()
    {
        var id = Guid.NewGuid();

        _orders.Tell(new PlaceOrder(id, stockedItem(), 1, 75_000m));
        await reachesStage(id, "Waiting for approval");
        await Eventually(() => _store.ApprovalRequests.ShouldContain(id));

        _orders.Tell(new ManagerDecision(id, true, "Grace"));

        await reaches(id, new OrderStatus(id, "Completed", true));
        _store.Payments.ShouldContain(id);
    }

    [Fact]
    public async Task a_rejected_order_stops_without_payment()
    {
        var id = Guid.NewGuid();

        _orders.Tell(new PlaceOrder(id, stockedItem(), 1, 75_000m));
        await reachesStage(id, "Waiting for approval");
        _orders.Tell(new ManagerDecision(id, false, "Grace"));

        await reaches(id, new OrderStatus(id, "Failed", false));
        await Eventually(() => _store.NotificationsFor(id).Last().ShouldBe("Order was rejected by approver"));
        _store.Payments.ShouldNotContain(id);
    }

    [Fact]
    public async Task an_order_nobody_approves_is_cancelled_by_the_timeout()
    {
        var id = Guid.NewGuid();

        _orders.Tell(new PlaceOrder(id, stockedItem(), 1, 75_000m));
        await reachesStage(id, "Waiting for approval");

        Clock.Advance(TimeSpan.FromDays(1));
        (await StateOf<OrderStatus>(_orders, id)).Stage.ShouldBe("Waiting for approval");
        Clock.Advance(TimeSpan.FromDays(1));

        await reaches(id, new OrderStatus(id, "Failed", false));
        await Eventually(() => 
            _store.NotificationsFor(id).Last().ShouldBe("Cancelling order because it didn't receive an approval"));

        // A late answer is ignored by the finished order
        _orders.Tell(new ManagerDecision(id, true, "Grace"));
        (await StateOf<OrderStatus>(_orders, id)).Stage.ShouldBe("Failed");
        _store.Payments.ShouldNotContain(id);
    }

    [Fact]
    public async Task an_order_without_stock_fails_at_once()
    {
        var item = stockedItem(quantity: 1);
        var id = Guid.NewGuid();

        _orders.Tell(new PlaceOrder(id, item, 5, 100m));

        await reaches(id, new OrderStatus(id, "Failed", false));
        await Eventually(() => _store.NotificationsFor(id).Last().ShouldBe($"Insufficient inventory for {item}"));
    }

    [Fact]
    public async Task a_stock_update_that_keeps_failing_fails_the_order()
    {
        var item = stockedItem();
        _store.BrokenStockUpdates.Add(item);
        var id = Guid.NewGuid();

        _orders.Tell(new PlaceOrder(id, item, 1, 100m));

        await reaches(id, new OrderStatus(id, "Failed", false));
        await Eventually(() => _store.NotificationsFor(id).Last()
            .ShouldBe($"Order {id} Failed! Details: Stock for {item} could not be updated"));
    }

    // Akka.NET-specific: timers live in memory, so the order re-arms its approval timeout when it comes back. The
    // Wolverine version keeps the timeout in the message store and needs no such test
    [Fact]
    public async Task an_order_that_restarts_while_waiting_still_times_out()
    {
        var id = Guid.NewGuid();
        _orders.Tell(new PlaceOrder(id, stockedItem(), 1, 75_000m));
        await reachesStage(id, "Waiting for approval");

        var order = await Sys.ActorSelection($"/user/orders/{id:N}").ResolveOne(TimeSpan.FromSeconds(3));
        Watch(order);
        order.Tell(PoisonPill.Instance);
        ExpectTerminated(order);

        // The next message recreates the order from its journal
        (await StateOf<OrderStatus>(_orders, id)).Stage.ShouldBe("Waiting for approval");
        Clock.Advance(TimeSpan.FromDays(2));

        await reaches(id, new OrderStatus(id, "Failed", false));
    }
}
