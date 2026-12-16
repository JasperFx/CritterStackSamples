using MassTransit;
using MassTransit.Testing;
using MassTransitWorkflows.OrderApproval;

namespace MassTransitWorkflows.Tests;

// The Wolverine sample's OrderApprovalTests, through the MassTransit test harness
public class OrderApprovalTests : HarnessContext
{
    // Two days in production, a fifth of a second here
    protected override OrderSettings OrderSettings => new() { ApprovalWindow = TimeSpan.FromMilliseconds(200) };

    private ISagaStateMachineTestHarness<OrderStateMachine, OrderState> Orders => Saga<OrderStateMachine, OrderState>();

    private string stockedItem(int quantity = 10)
    {
        var item = $"item-{Guid.NewGuid():N}";
        Store.Stock(item, quantity);
        return item;
    }

    // Wait until the order reaches a state, then read it
    private async Task<OrderState> reaches(Guid id, Func<OrderStateMachine, State> state)
    {
        (await Orders.Exists(id, state)).ShouldNotBeNull();
        return Orders.Sagas.Contains(id)!;
    }

    private Task<bool> notified(Guid id, string text)
        => Harness.Consumed.Any<NotifyCustomer>(x => x.Context.Message.OrderId == id && x.Context.Message.Text == text);

    [Fact]
    public async Task a_small_order_needs_no_approval()
    {
        var item = stockedItem();
        var id = Guid.NewGuid();

        await Harness.Bus.Publish(new PlaceOrder(id, item, 2, 300m));

        (await reaches(id, x => x.Completed)).Processed.ShouldBe(true);
        (await notified(id, $"Order {id} has completed!")).ShouldBeTrue();
        Store.StockOf(item).ShouldBe(8);
    }

    [Fact]
    public async Task a_big_order_waits_for_the_manager_then_carries_on()
    {
        var id = Guid.NewGuid();

        await Harness.Bus.Publish(new PlaceOrder(id, stockedItem(), 1, 75_000m));
        await reaches(id, x => x.WaitingForApproval);
        (await Harness.Consumed.Any<RequestApproval>(x => x.Context.Message.OrderId == id)).ShouldBeTrue();

        await Harness.Bus.Publish(new ManagerDecision(id, true, "Grace"));

        (await reaches(id, x => x.Completed)).Processed.ShouldBe(true);
        Store.Payments.ShouldContain(id);
    }

    [Fact]
    public async Task a_rejected_order_stops_without_payment()
    {
        var id = Guid.NewGuid();

        await Harness.Bus.Publish(new PlaceOrder(id, stockedItem(), 1, 75_000m));
        await reaches(id, x => x.WaitingForApproval);
        await Harness.Bus.Publish(new ManagerDecision(id, false, "Grace"));

        (await reaches(id, x => x.Failed)).Processed.ShouldBe(false);
        (await notified(id, "Order was rejected by approver")).ShouldBeTrue();
        Store.Payments.ShouldNotContain(id);
    }

    [Fact]
    public async Task an_order_nobody_approves_is_cancelled_by_the_timeout()
    {
        var id = Guid.NewGuid();

        await Harness.Bus.Publish(new PlaceOrder(id, stockedItem(), 1, 75_000m));

        // The real clock runs out the shrunken window
        await reaches(id, x => x.Failed);
        (await notified(id, "Cancelling order because it didn't receive an approval")).ShouldBeTrue();

        // A late answer is ignored by OnUnhandledEvent, rather than faulted
        await Harness.Bus.Publish(new ManagerDecision(id, true, "Grace"));
        (await Orders.Consumed.Any<ManagerDecision>(x => x.Context.Message.OrderId == id)).ShouldBeTrue();
        (await Harness.Published.Any<Fault<ManagerDecision>>()).ShouldBeFalse();
        Store.Payments.ShouldNotContain(id);
    }

    [Fact]
    public async Task an_order_without_stock_fails_at_once()
    {
        var item = stockedItem(quantity: 1);
        var id = Guid.NewGuid();

        await Harness.Bus.Publish(new PlaceOrder(id, item, 5, 100m));

        (await reaches(id, x => x.Failed)).Processed.ShouldBe(false);
        (await notified(id, $"Insufficient inventory for {item}")).ShouldBeTrue();
    }

    [Fact]
    public async Task a_stock_update_that_keeps_failing_fails_the_order()
    {
        var item = stockedItem();
        Store.BrokenStockUpdates.Add(item);
        var id = Guid.NewGuid();

        await Harness.Bus.Publish(new PlaceOrder(id, item, 1, 100m));

        await reaches(id, x => x.Failed);
        (await Harness.Published.Any<Fault<UpdateInventory>>()).ShouldBeTrue();
        (await notified(id, $"Order {id} Failed! Details: Stock for {item} could not be updated")).ShouldBeTrue();
    }
}
