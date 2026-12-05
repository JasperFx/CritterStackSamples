using JasperFx.Events;
using ProcessManagerViaHandlers.OrderFulfillment;
using ProcessManagerViaHandlers.OrderFulfillment.Handlers;
using Wolverine.Tracking;

namespace ProcessManagerViaHandlers.Tests.OrderFulfillment;

public class when_starting_a_fulfillment(AppFixture fixture) : IntegrationContext(fixture)
{
    [Fact]
    public async Task creates_the_stream_with_the_started_event()
    {
        var command = new StartOrderFulfillment(
            OrderFulfillmentStateId: Guid.NewGuid(),
            CustomerId: Guid.NewGuid(),
            TotalAmount: 129.99m);

        // InvokeMessageAndWaitAsync drives the handler through Wolverine, including the
        // Marten transaction. When it returns, the first event has been committed.
        var session = await Run(command);

        var events = await EventsFor(command.OrderFulfillmentStateId);
        events.Single().ShouldBe(new OrderFulfillmentStarted(command.OrderFulfillmentStateId, command.CustomerId, command.TotalAmount));

        // The payment timer is scheduled, not delivered
        var timeout = session.Scheduled.Envelopes().Single(x => x.Message is PaymentTimeout);
        timeout.ScheduledTime.ShouldNotBeNull();
        timeout.ScheduledTime.Value.ShouldBeGreaterThan(
            DateTimeOffset.UtcNow.Add(StartOrderFulfillmentHandler.DefaultPaymentTimeoutWindow).AddMinutes(-1));

        // Inline snapshot must have projected the event into the aggregate document.
        var state = await StateOf(command.OrderFulfillmentStateId);
        state.ShouldNotBeNull();
        state.Id.ShouldBe(command.OrderFulfillmentStateId);
        state.CustomerId.ShouldBe(command.CustomerId);
        state.TotalAmount.ShouldBe(command.TotalAmount);
        state.IsTerminal.ShouldBeFalse();
    }

    [Fact]
    public async Task starting_the_same_process_twice_throws_and_first_start_wins()
    {
        var id = Guid.NewGuid();

        await Run(new StartOrderFulfillment(id, Guid.NewGuid(), 100m));

        // MartenOps.StartStream forbids duplicate stream creation. On a second start with the same
        // id, Marten throws ExistingStreamIdCollisionException and Wolverine propagates it through
        // InvokeMessageAndWaitAsync. No swallowing, no silent drop.
        var thrown = await Should.ThrowAsync<ExistingStreamIdCollisionException>(async () =>
        {
            await Host.InvokeMessageAndWaitAsync(new StartOrderFulfillment(id, Guid.NewGuid(), 200m));
        });

        thrown.Id.ShouldBe(id);
        thrown.AggregateType.ShouldBe(typeof(OrderFulfillmentState));

        // The first start's data must still be intact; the second start's transaction rolled back.
        var events = await EventsFor(id);
        events.Single().ShouldBeOfType<OrderFulfillmentStarted>().TotalAmount.ShouldBe(100m);
    }
}
