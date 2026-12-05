using Alba;
using ProcessManagerViaHandlers.OrderFulfillment;
using Wolverine;
using Wolverine.Tracking;

namespace ProcessManagerViaHandlers.Tests.OrderFulfillment;

/// <summary>
/// The HTTP surface, through Alba. Each request runs inside a tracked session, so the test waits for the
/// message the endpoint cascaded, and whatever the handler did with it, before it asserts.
/// </summary>
public class OrderFulfillmentEndpointTests(AppFixture fixture) : IntegrationContext(fixture)
{
    private Task post(string url, object? body = null, int status = 204)
        => Host.TrackActivity().Timeout(TimeSpan.FromSeconds(30))
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(_ => Host.Scenario(x =>
            {
                if (body is null) x.Post.Url(url);
                else x.Post.Json(body).ToUrl(url);

                x.StatusCodeShouldBe(status);
            })));

    [Fact]
    public async Task the_whole_process_over_http()
    {
        var id = Guid.NewGuid();

        await post("/orders/start", new StartOrderFulfillment(id, Guid.NewGuid(), 30m), 202);
        await post($"/orders/{id}/payment?amount=30");
        await post($"/orders/{id}/reservation");

        var inFlight = await Host.GetAsJson<OrderFulfillmentState>($"/orders/{id}");
        inFlight!.PaymentConfirmed.ShouldBeTrue();
        inFlight.ItemsReserved.ShouldBeTrue();
        inFlight.IsTerminal.ShouldBeFalse();

        await post($"/orders/{id}/shipment?trackingNumber=1Z999");

        var done = await Host.GetAsJson<OrderFulfillmentState>($"/orders/{id}");
        done!.IsCompleted.ShouldBeTrue();
    }

    [Fact]
    public async Task cancelling_over_http()
    {
        var id = Guid.NewGuid();

        await post("/orders/start", new StartOrderFulfillment(id, Guid.NewGuid(), 30m), 202);
        await post($"/orders/{id}/cancel?reason=Changed%20my%20mind");

        (await StateOf(id))!.IsCancelled.ShouldBeTrue();
    }

    [Fact]
    public async Task an_unknown_process_is_a_404()
    {
        await Host.Scenario(x =>
        {
            x.Get.Url($"/orders/{Guid.NewGuid()}");
            x.StatusCodeShouldBe(404);
        });
    }
}
