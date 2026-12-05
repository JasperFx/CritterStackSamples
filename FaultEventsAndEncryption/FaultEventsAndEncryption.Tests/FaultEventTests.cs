using Alba;
using JasperFx.Core;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;
using Wolverine.Tracking;

namespace FaultEventsAndEncryption.Tests;

[Collection(nameof(AppCollection))]
public class FaultEventTests(AppFixture fixture)
{
    private Task<ITrackedSession> send(object message) => fixture.Host.TrackActivity()
        .IncludeExternalTransports()
        .DoNotAssertOnExceptionsDetected()
        .Timeout(15.Seconds())
        .SendMessageAndWaitAsync(message);

    [Fact]
    public async Task a_failed_order_publishes_a_fault_that_its_subscriber_handles()
    {
        var order = new OrderPlaced(Guid.NewGuid(), "SKU-1");

        var session = await send(order);

        session.MovedToErrorQueue.SingleMessage<OrderPlaced>().ShouldBe(order);

        var fault = session.AutoFaultsPublished.SingleMessage<Fault<OrderPlaced>>();
        fault.Message.ShouldBe(order);
        fault.Exception.Type.ShouldBe(typeof(InvalidOperationException).FullName);

        // OrderPlacedFaultHandler saw it, and knew Wolverine published it
        fixture.Host.Services.GetRequiredService<FaultLog>().All
            .ShouldContain(new FaultRecord(nameof(OrderPlaced), order.Id.ToString(), typeof(InvalidOperationException).FullName!, true));
    }

    [Fact]
    public async Task chatter_that_opted_out_fails_without_a_fault()
    {
        var session = await send(new HighVolumeChatter(42));

        session.MovedToErrorQueue.SingleMessage<HighVolumeChatter>().Tick.ShouldBe(42);
        session.AutoFaultsPublished.MessagesOf<Fault<HighVolumeChatter>>().ShouldBeEmpty();
    }

    [Fact]
    public async Task a_declined_payment_publishes_a_fault_too()
    {
        var session = await send(new PaymentDetails("4111-1111-1111-9999", PaymentDetailsHandler.Limit + 1));

        session.AutoFaultsPublished.SingleMessage<Fault<PaymentDetails>>()
            .Exception.Type.ShouldBe(typeof(PaymentDeclinedException).FullName);

        session.Executed.MessagesOf<Fault<PaymentDetails>>().ShouldHaveSingleItem();
    }

    [Fact]
    public async Task the_faults_can_be_read_over_http()
    {
        await send(new OrderPlaced(Guid.NewGuid(), "SKU-2"));

        var faults = await fixture.Host.GetAsJson<FaultRecord[]>("/faults");
        faults!.ShouldContain(x => x.MessageType == nameof(OrderPlaced));
    }

    [Fact]
    public async Task post_an_order_over_http()
    {
        var order = new OrderPlaced(Guid.NewGuid(), "SKU-3");

        // POST /orders only hands the order to Wolverine (202 Accepted), so wait
        // for everything it set off, the failure and its fault included
        var session = await fixture.Host.TrackActivity()
            .DoNotAssertOnExceptionsDetected()
            .Timeout(15.Seconds())
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(async _ =>
            {
                await fixture.Host.Scenario(x =>
                {
                    x.Post.Json(order).ToUrl("/orders");
                    x.StatusCodeShouldBe(202);
                });
            }));

        session.AutoFaultsPublished.SingleMessage<Fault<OrderPlaced>>().Message.ShouldBe(order);
    }
}
