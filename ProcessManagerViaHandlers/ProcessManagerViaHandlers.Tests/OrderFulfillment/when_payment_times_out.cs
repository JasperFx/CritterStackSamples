using ProcessManagerViaHandlers.OrderFulfillment;
using ProcessManagerViaHandlers.OrderFulfillment.Handlers;

namespace ProcessManagerViaHandlers.Tests.OrderFulfillment;

public class when_payment_times_out(AppFixture fixture) : IntegrationContext(fixture)
{
    [Fact]
    public void unit_timeout_cancels_when_payment_not_yet_confirmed()
    {
        var state = new OrderFulfillmentState { Id = Guid.NewGuid() };

        var result = PaymentTimeoutHandler.Handle(new PaymentTimeout(state.Id), state).ToList();

        result.Single().ShouldBe(new OrderFulfillmentCancelled(state.Id, "Payment timed out"));
    }

    [Fact]
    public void unit_timeout_is_no_op_when_payment_already_confirmed()
    {
        var state = new OrderFulfillmentState
        {
            Id = Guid.NewGuid(),
            PaymentConfirmed = true
        };

        var result = PaymentTimeoutHandler.Handle(new PaymentTimeout(state.Id), state).ToList();

        result.ShouldBeEmpty();
    }

    [Fact]
    public async Task the_scheduled_timeout_cancels_an_unpaid_process()
    {
        var id = Guid.NewGuid();

        var started = await Run(new StartOrderFulfillment(id, Guid.NewGuid(), 10m));

        // Fifteen minutes pass: the tracked session delivers the PaymentTimeout it saw scheduled
        // right now, and waits for the handler and its Marten transaction to finish
        var played = await started.PlayScheduledMessagesAsync(TimeSpan.FromSeconds(30));
        played.Executed.SingleMessage<PaymentTimeout>().OrderFulfillmentStateId.ShouldBe(id);

        var events = await EventsFor(id);
        events.Count.ShouldBe(2);
        events[1].ShouldBe(new OrderFulfillmentCancelled(id, "Payment timed out"));

        (await StateOf(id))!.IsCancelled.ShouldBeTrue();
    }

    [Fact]
    public async Task payment_before_timeout_silences_the_timer()
    {
        var id = Guid.NewGuid();

        var started = await Run(new StartOrderFulfillment(id, Guid.NewGuid(), 10m));

        // Payment arrives before the scheduled timeout fires.
        await Run(new PaymentConfirmed(id, 10m));

        // Now the timer fires. The timeout handler observes state.PaymentConfirmed == true, and yields
        // nothing: no need to cancel the scheduled message, the state decides
        var played = await started.PlayScheduledMessagesAsync(TimeSpan.FromSeconds(30));
        played.Executed.SingleMessage<PaymentTimeout>();

        var events = await EventsFor(id);
        events.Select(x => x.GetType()).ShouldBe([typeof(OrderFulfillmentStarted), typeof(PaymentConfirmed)]);

        var state = await StateOf(id);
        state.ShouldNotBeNull();
        state.IsCancelled.ShouldBeFalse();
        state.PaymentConfirmed.ShouldBeTrue();
    }
}
