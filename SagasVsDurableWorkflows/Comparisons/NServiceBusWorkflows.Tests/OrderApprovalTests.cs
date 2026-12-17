using NServiceBus.Testing;
using NServiceBusWorkflows.OrderApproval;

namespace NServiceBusWorkflows.Tests;

// The Wolverine sample's OrderApprovalTests, as NServiceBus tests them: TestableSaga runs one saga in memory, with no
// endpoint, transport or storage. The handlers are not in the loop, so each one's reply is simulated
public class OrderApprovalTests
{
    private readonly Storefront _store = new();
    private readonly List<TestableSaga<OrderSaga, OrderData>.HandleResult> _results = [];

    private TestableSaga<OrderSaga, OrderData> newSaga(bool stockUpdateReplies = true)
    {
        var saga = new TestableSaga<OrderSaga, OrderData>(() => new OrderSaga());
        saga.SimulateReply<ReserveInventory, InventoryChecked>(x => new InventoryChecked(x.OrderId, _store.HasStock(x.Item, x.Quantity)));
        saga.SimulateReply<ProcessPayment, PaymentProcessed>(x =>
        {
            _store.Payments.Add(x.OrderId);
            return new PaymentProcessed(x.OrderId);
        });

        // A stock update that keeps failing never replies; its exception would be in the error queue
        if (stockUpdateReplies) saga.SimulateReply<UpdateInventory, InventoryUpdated>(x => new InventoryUpdated(x.OrderId));

        return saga;
    }

    // Handle a message, then every simulated reply it set off. Generic, because TestableSaga finds the saga by the
    // message's compile-time type
    private async Task<TestableSaga<OrderSaga, OrderData>.HandleResult> run<T>(TestableSaga<OrderSaga, OrderData> saga, T message)
    {
        var result = await saga.Handle(message);
        _results.Add(result);
        while (saga.HasQueuedMessages)
        {
            result = await saga.HandleQueuedMessage();
            _results.Add(result);
        }

        return result;
    }

    private async Task<TestableSaga<OrderSaga, OrderData>.HandleResult> advance(TestableSaga<OrderSaga, OrderData> saga, TimeSpan by)
    {
        var results = await saga.AdvanceTime(by);
        _results.AddRange(results);
        return results.Last();
    }

    private string[] notifications(Guid orderId)
        => _results.SelectMany(x => x.Context.SentMessages).Select(x => x.Message).OfType<NotifyCustomer>()
            .Where(x => x.OrderId == orderId).Select(x => x.Text).ToArray();

    private bool paymentRequested(Guid orderId)
        => _results.Any(x => x.FindSentMessage<ProcessPayment>()?.OrderId == orderId);

    private string stockedItem(int quantity = 10)
    {
        var item = $"item-{Guid.NewGuid():N}";
        _store.Stock(item, quantity);
        return item;
    }

    [Fact]
    public async Task a_small_order_needs_no_approval()
    {
        var saga = newSaga();
        var id = Guid.NewGuid();

        var last = await run(saga, new PlaceOrder(id, stockedItem(), 2, 300m));

        notifications(id).Last().ShouldBe($"Order {id} has completed!");
        last.Completed.ShouldBeTrue();
        last.SagaDataSnapshot.Processed.ShouldBe(true);
    }

    [Fact]
    public async Task a_big_order_waits_for_the_manager_then_carries_on()
    {
        var saga = newSaga();
        var id = Guid.NewGuid();

        var waiting = await run(saga, new PlaceOrder(id, stockedItem(), 1, 75_000m));
        waiting.FindSentMessage<RequestApproval>().ShouldNotBeNull();
        waiting.SagaDataSnapshot.Stage.ShouldBe("Waiting for approval");

        var last = await run(saga, new ManagerDecision(id, true, "Grace"));

        last.Completed.ShouldBeTrue();
        last.SagaDataSnapshot.Stage.ShouldBe("Completed");
        _store.Payments.ShouldContain(id);
    }

    [Fact]
    public async Task a_rejected_order_stops_without_payment()
    {
        var saga = newSaga();
        var id = Guid.NewGuid();

        await run(saga, new PlaceOrder(id, stockedItem(), 1, 75_000m));
        var last = await run(saga, new ManagerDecision(id, false, "Grace"));

        notifications(id).Last().ShouldBe("Order was rejected by approver");
        paymentRequested(id).ShouldBeFalse();
        last.SagaDataSnapshot.Processed.ShouldBe(false);
    }

    [Fact]
    public async Task an_order_nobody_approves_is_cancelled_by_the_timeout()
    {
        var saga = newSaga();
        var id = Guid.NewGuid();

        await run(saga, new PlaceOrder(id, stockedItem(), 1, 75_000m));

        // A day passes, then the second one
        (await saga.AdvanceTime(TimeSpan.FromDays(1))).ShouldBeEmpty();
        var last = await advance(saga, TimeSpan.FromDays(1));

        notifications(id).Last().ShouldBe("Cancelling order because it didn't receive an approval");
        last.Completed.ShouldBeTrue();
        last.SagaDataSnapshot.Stage.ShouldBe("Failed");

        // A late answer finds no saga. In an endpoint NServiceBus logs it and drops it; TestableSaga throws instead,
        // because it has no saga to give the message to
        await Should.ThrowAsync<Exception>(() => saga.Handle(new ManagerDecision(id, true, "Grace")));
        paymentRequested(id).ShouldBeFalse();
    }

    [Fact]
    public async Task an_order_without_stock_fails_at_once()
    {
        var saga = newSaga();
        var item = stockedItem(quantity: 1);
        var id = Guid.NewGuid();

        var last = await run(saga, new PlaceOrder(id, item, 5, 100m));

        notifications(id).Last().ShouldBe($"Insufficient inventory for {item}");
        last.SagaDataSnapshot.Processed.ShouldBe(false);
    }

    // The Wolverine test checks that the update went to the dead letter queue after its retries and that its exception
    // reached the customer. Here the saga only sees the watchdog fire, and the retries are endpoint configuration that
    // TestableSaga doesn't run (StorefrontHandlerTests checks that the handler throws)
    [Fact]
    public async Task a_stock_update_that_never_completes_fails_the_order()
    {
        var saga = newSaga(stockUpdateReplies: false);
        var id = Guid.NewGuid();

        var updating = await run(saga, new PlaceOrder(id, stockedItem(), 1, 100m));
        updating.FindSentMessage<UpdateInventory>().ShouldNotBeNull();
        updating.FindTimeoutMessage<InventoryUpdateOverdue>().ShouldNotBeNull();

        var last = await advance(saga, OrderSaga.InventoryUpdateWindow);

        notifications(id).Last().ShouldBe($"Order {id} Failed! Details: the stock update did not complete");
        last.SagaDataSnapshot.Stage.ShouldBe("Failed");
    }
}

public class StorefrontHandlerTests
{
    [Fact]
    public async Task a_stock_update_for_a_broken_item_throws_so_it_is_retried()
    {
        var store = new Storefront();
        store.BrokenStockUpdates.Add("widget");
        var handler = new StorefrontHandler(store);

        await Should.ThrowAsync<InvalidOperationException>(() =>
            handler.Handle(new UpdateInventory(Guid.NewGuid(), "widget", 1), new TestableMessageHandlerContext()));
    }

    [Fact]
    public async Task reserving_replies_whether_there_is_stock()
    {
        var store = new Storefront();
        store.Stock("widget", 3);
        var context = new TestableMessageHandlerContext();
        var id = Guid.NewGuid();

        await new StorefrontHandler(store).Handle(new ReserveInventory(id, "widget", 5), context);

        context.RepliedMessages.Single().Message.ShouldBe(new InventoryChecked(id, false));
    }
}
