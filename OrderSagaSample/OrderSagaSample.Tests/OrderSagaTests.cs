using Alba;
using JasperFx.Core;
using Microsoft.Extensions.Logging.Abstractions;
using OrderSagaSample.Orders;
using Wolverine;
using Wolverine.Tracking;

namespace OrderSagaSample.Tests;

[Collection(nameof(AppCollection))]
public class OrderSagaTests(AppFixture fixture)
{
    private IAlbaHost Host => fixture.Host;

    private static string newOrderId() => $"order-{Guid.NewGuid():N}";

    // POST, and wait for everything the request set off (the StartOrder, the saga, its timeout)
    private Task<ITrackedSession> post(string url, object? body = null)
        => Host.TrackActivity().Timeout(30.Seconds())
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(_ => Host.Scenario(x =>
            {
                if (body is null) x.Post.Url(url);
                else x.Post.Json(body).ToUrl(url);

                x.StatusCodeShouldBe(202);
            })));

    private Task orderShouldBeGone(string id)
        => Host.Scenario(x =>
        {
            x.Get.Url($"/orders/{id}");
            x.StatusCodeShouldBe(404);
        });

    [Fact]
    public void start_is_a_pure_function()
    {
        // No host at all: Start() returns the new saga and the timeout to schedule
        var (order, timeout) = Order.Start(new StartOrder("abc"), NullLogger<Order>.Instance);

        order.Id.ShouldBe("abc");
        timeout.ShouldBe(new OrderTimeout("abc"));
        timeout.DelayTime.ShouldBe(1.Minutes());
    }

    [Fact]
    public async Task starting_an_order_creates_the_saga_and_schedules_its_timeout()
    {
        var id = newOrderId();

        var session = await post("/orders", new StartOrder(id));

        // The timeout isn't delivered now, it's scheduled a minute out
        session.Scheduled.SingleMessage<OrderTimeout>().Id.ShouldBe(id);

        var order = await Host.GetAsJson<Order>($"/orders/{id}");
        order!.Id.ShouldBe(id);

        var all = await Host.GetAsJson<Order[]>("/orders");
        all!.ShouldContain(x => x.Id == id);
    }

    [Fact]
    public async Task completing_an_order_deletes_the_saga()
    {
        var id = newOrderId();
        await post("/orders", new StartOrder(id));

        await post($"/orders/{id}/complete");

        await orderShouldBeGone(id);
    }

    [Fact]
    public async Task an_order_nobody_completes_is_deleted_by_the_timeout()
    {
        var id = newOrderId();
        var session = await post("/orders", new StartOrder(id));

        // A minute passes: deliver the scheduled OrderTimeout now instead of waiting for it
        await session.PlayScheduledMessagesAsync(30.Seconds());

        await orderShouldBeGone(id);

        // Completing it now lands in NotFound(), which only logs: no error, nothing dead lettered
        var late = await post($"/orders/{id}/complete");
        late.MovedToErrorQueue.Envelopes().ShouldBeEmpty();
        late.Executed.SingleMessage<CompleteOrder>().Id.ShouldBe(id);
    }

    [Fact]
    public async Task completing_an_order_that_never_existed_goes_to_not_found()
    {
        var session = await Host.InvokeMessageAndWaitAsync(new CompleteOrder(newOrderId()));

        session.AllExceptions().ShouldBeEmpty();
    }
}
