using ProcessManagerViaHandlers.OrderFulfillment;

namespace ProcessManagerViaHandlers.Tests.OrderFulfillment;

public class when_completing_a_fulfillment(AppFixture fixture) : IntegrationContext(fixture)
{
    [Fact]
    public async Task happy_path_ends_with_OrderFulfillmentCompleted()
    {
        var id = Guid.NewGuid();

        await Run(new StartOrderFulfillment(id, Guid.NewGuid(), 249.00m));
        await Run(new PaymentConfirmed(id, 249.00m));
        await Run(new ItemsReserved(id, Guid.NewGuid()));
        await Run(new ShipmentConfirmed(id, "TRACK-ABC"));

        var events = await EventsFor(id);
        events.Select(x => x.GetType()).ShouldBe([
            typeof(OrderFulfillmentStarted),
            typeof(PaymentConfirmed),
            typeof(ItemsReserved),
            typeof(ShipmentConfirmed),
            typeof(OrderFulfillmentCompleted)
        ]);

        var state = await StateOf(id);
        state.ShouldNotBeNull();
        state.IsCompleted.ShouldBeTrue();
        state.IsCancelled.ShouldBeFalse();
        state.PaymentConfirmed.ShouldBeTrue();
        state.ItemsReserved.ShouldBeTrue();
        state.ShipmentConfirmed.ShouldBeTrue();
    }

    [Fact]
    public async Task messages_arriving_out_of_order_still_complete_the_process()
    {
        var id = Guid.NewGuid();

        // Payment is deliberately last here. Any permutation of the three gates should complete.
        await Run(new StartOrderFulfillment(id, Guid.NewGuid(), 50m));
        await Run(new ShipmentConfirmed(id, "TRACK-1"));
        await Run(new ItemsReserved(id, Guid.NewGuid()));
        await Run(new PaymentConfirmed(id, 50m));

        (await StateOf(id))!.IsCompleted.ShouldBeTrue();
    }

    [Fact]
    public async Task duplicate_integration_event_is_a_no_op()
    {
        var id = Guid.NewGuid();

        await Run(new StartOrderFulfillment(id, Guid.NewGuid(), 75m));
        await Run(new PaymentConfirmed(id, 75m));
        await Run(new PaymentConfirmed(id, 75m));

        var events = await EventsFor(id);
        events.Select(x => x.GetType()).ShouldBe([typeof(OrderFulfillmentStarted), typeof(PaymentConfirmed)]);
    }

    [Fact]
    public async Task integration_events_after_completion_are_ignored()
    {
        var id = Guid.NewGuid();

        await Run(new StartOrderFulfillment(id, Guid.NewGuid(), 10m));
        await Run(new PaymentConfirmed(id, 10m));
        await Run(new ItemsReserved(id, Guid.NewGuid()));
        await Run(new ShipmentConfirmed(id, "TRACK-1"));

        // Duplicate ShipmentConfirmed after terminal state. The completion guard must ignore it.
        await Run(new ShipmentConfirmed(id, "TRACK-2"));

        (await EventsFor(id)).Count.ShouldBe(5);
    }
}
