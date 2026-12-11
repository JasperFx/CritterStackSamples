using Alba;
using Marten;
using ServerlessWithOutbox.Orders;
using Wolverine;
using Wolverine.Http;
using Wolverine.Tracking;

namespace ServerlessWithOutbox.Tests;

[Collection(nameof(AppCollection))]
public class OrderTests(AppFixture fixture)
{
    private IAlbaHost Host => fixture.Host;

    private async Task<Order> LoadOrder(Guid id)
    {
        await using var session = Host.DocumentStore().QuerySession();
        return (await session.LoadAsync<Order>(id, TestContext.Current.CancellationToken))!;
    }

    [Fact]
    public async Task placing_an_order_stores_it_and_publishes_order_placed()
    {
        Guid id = default;

        var tracked = await Host.ExecuteAndWaitAsync(async () =>
        {
            var result = await Host.Scenario(x =>
            {
                x.Post.Json(new PlaceOrder("widget", 2)).ToUrl("/orders");
                x.StatusCodeShouldBe(201);
            });

            id = (await result.ReadAsJsonAsync<CreationResponse<Guid>>())!.Value;
        });

        tracked.Sent.SingleMessage<OrderPlaced>().OrderId.ShouldBe(id);

        var order = await LoadOrder(id);
        order.Sku.ShouldBe("widget");
        order.Confirmed.ShouldBeFalse();
    }

    [Fact]
    public async Task an_invalid_order_is_refused()
    {
        await Host.Scenario(x =>
        {
            x.Post.Json(new PlaceOrder("", 0)).ToUrl("/orders");
            x.StatusCodeShouldBe(400);
        });
    }

    [Fact]
    public async Task the_audit_runs_at_the_durability_pass_and_not_with_the_handler()
    {
        var id = Guid.CreateVersion7();
        await using (var session = Host.DocumentStore().LightweightSession())
        {
            session.Store(new Order { Id = id, Sku = "widget", Quantity = 1 });
            await session.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        // What the push receiver does with a pushed OrderPlaced: handle it inline
        await Host.MessageBus().InvokeAsync(new OrderPlaced(id, "widget", 1), TestContext.Current.CancellationToken);

        var confirmed = await LoadOrder(id);
        confirmed.Confirmed.ShouldBeTrue();
        // AuditOrder is in the durable inbox. Nothing in the process will ever pick it up
        confirmed.Audited.ShouldBeFalse();

        // What the scheduler triggers
        var report = await Host.RunDurabilityPassAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);
        report.IncomingRecovered.ShouldBe(1);

        (await LoadOrder(id)).Audited.ShouldBeTrue();
    }
}
