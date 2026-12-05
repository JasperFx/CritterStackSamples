using Alba;
using EventSourcedSagas.Fulfillment;
using JasperFx.Core;
using Wolverine;
using Wolverine.Tracking;

namespace EventSourcedSagas.Specs;

// The HTTP endpoints that start and signal an order fulfillment, end to end: each POST hands the saga its message
// through the outbox, and the tracked session waits for the saga to handle it before the test reads the saga back
[Collection(nameof(FulfillmentCollection))]
public class the_fulfillment_endpoints(MartenFulfillmentServices services) : IAsyncLifetime
{
    private readonly Guid _id = Guid.NewGuid();

    public async ValueTask InitializeAsync() => await services.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private Task<ITrackedSession> post(string url, object body)
        => services.Host.TrackActivity().Timeout(30.Seconds())
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(_ => services.Host.Scenario(x =>
            {
                x.Post.Json(body).ToUrl(url);
                x.StatusCodeShouldBe(202);
            })));

    private async Task<OrderFulfillment> get() => (await services.Host.GetAsJson<OrderFulfillment>($"/fulfillments/{_id}"))!;

    [Fact]
    public async Task an_order_is_started_paid_and_shipped_over_http()
    {
        await post("/fulfillments", new StartOrderFulfillment(_id, Guid.NewGuid(), 100m));
        await post($"/fulfillments/{_id}/payments", new Payment(100m));

        var paid = await get();
        paid.IsPaid.ShouldBeTrue();
        paid.Version.ShouldBe(2);

        await post($"/fulfillments/{_id}/shipment", new Shipment("1Z999AA10123456784"));

        (await get()).IsShipped.ShouldBeTrue();
    }

    [Fact]
    public async Task a_cancelled_order_is_completed()
    {
        await post("/fulfillments", new StartOrderFulfillment(_id, Guid.NewGuid(), 100m));
        await post($"/fulfillments/{_id}/cancel", new Cancellation("The customer changed their mind"));

        var cancelled = await get();
        cancelled.CancellationReason.ShouldBe("The customer changed their mind");
        cancelled.CompletedAt.ShouldNotBeNull();
    }

    [Fact]
    public async Task an_order_that_never_started_is_not_found()
        => await services.Host.Scenario(x =>
        {
            x.Get.Url($"/fulfillments/{Guid.NewGuid()}");
            x.StatusCodeShouldBe(404);
        });
}
