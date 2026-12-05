using ProcessManagerViaHandlers.OrderFulfillment;

namespace ProcessManagerViaHandlers.Tests.OrderFulfillment;

public class when_cancelling_a_fulfillment(AppFixture fixture) : IntegrationContext(fixture)
{
    [Fact]
    public async Task cancel_mid_process_marks_the_stream_cancelled()
    {
        var id = Guid.NewGuid();

        await Run(new StartOrderFulfillment(id, Guid.NewGuid(), 42m));
        await Run(new PaymentConfirmed(id, 42m));
        await Run(new CancelOrderFulfillment(id, "Fraud suspected"));

        var events = await EventsFor(id);
        events.Count.ShouldBe(3);
        events[2].ShouldBe(new OrderFulfillmentCancelled(id, "Fraud suspected"));

        var state = await StateOf(id);
        state.ShouldNotBeNull();
        state.IsCancelled.ShouldBeTrue();
        state.IsCompleted.ShouldBeFalse();
    }

    [Fact]
    public async Task integration_events_after_cancellation_are_ignored()
    {
        var id = Guid.NewGuid();

        await Run(new StartOrderFulfillment(id, Guid.NewGuid(), 99m));
        await Run(new CancelOrderFulfillment(id, "Customer changed mind"));

        // Warehouse did not know about the cancellation in time and still sends a reservation event.
        await Run(new ItemsReserved(id, Guid.NewGuid()));
        await Run(new PaymentConfirmed(id, 99m));

        var events = await EventsFor(id);
        events.Select(x => x.GetType()).ShouldBe([typeof(OrderFulfillmentStarted), typeof(OrderFulfillmentCancelled)]);
    }

    [Fact]
    public async Task second_cancel_is_a_no_op()
    {
        var id = Guid.NewGuid();

        await Run(new StartOrderFulfillment(id, Guid.NewGuid(), 5m));
        await Run(new CancelOrderFulfillment(id, "First reason"));
        await Run(new CancelOrderFulfillment(id, "Second reason"));

        var events = await EventsFor(id);
        events.Count.ShouldBe(2);
        events[1].ShouldBeOfType<OrderFulfillmentCancelled>().Reason.ShouldBe("First reason");
    }
}
