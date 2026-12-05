using Alba;
using Wolverine;
using Wolverine.Tracking;

namespace WebApiWithMarten.Tests;

// Every style of "create an order" stores the Order and publishes OrderCreated through
// the outbox to the durable "important" local queue
public class creating_orders(AppFixture fixture) : IntegrationContext(fixture)
{
    [Theory]
    [InlineData("/orders")]            // Wolverine.Http
    [InlineData("/orders/controller")] // MVC controller with IMartenOutbox
    [InlineData("/orders/minimal")]    // Minimal API with IMartenOutbox
    [InlineData("/orders/create")]     // Minimal API handing off to the CreateOrder handler
    public async Task through_http(string url)
    {
        var tracked = await PostAndWait(url, new CreateOrder("Five hats"));

        var envelope = tracked.Executed.Envelopes().Single(x => x.Message is OrderCreated);
        envelope.Destination.ShouldBe(new Uri("local://important"));

        var order = await LoadOrder(((OrderCreated)envelope.Message!).Id);
        order.Description.ShouldBe("Five hats");
    }

    [Fact]
    public async Task with_the_shorthand_handler()
    {
        var tracked = await Host.InvokeMessageAndWaitAsync(new CreateOrder("Two scarves"));

        var created = tracked.Executed.SingleMessage<OrderCreated>();
        (await LoadOrder(created.Id)).Description.ShouldBe("Two scarves");
    }

    [Fact]
    public async Task with_the_alternative_handler()
    {
        var tracked = await Host.InvokeMessageAndWaitAsync(new CreateUrgentOrder("One umbrella"));

        var envelope = tracked.Executed.Envelopes().Single(x => x.Message is OrderCreated);
        envelope.DeliverBy.ShouldNotBeNull();

        (await LoadOrder(((OrderCreated)envelope.Message!).Id)).Description.ShouldBe("One umbrella");
    }

    [Fact]
    public async Task with_the_longhand_handler()
    {
        var tracked = await Host.InvokeMessageAndWaitAsync(new CreateOrderLonghand("Three pairs of gloves"));

        var created = tracked.Executed.SingleMessage<OrderCreated>();
        (await LoadOrder(created.Id)).Description.ShouldBe("Three pairs of gloves");
    }

    [Fact]
    public async Task read_the_orders_back()
    {
        await PostAndWait("/orders", new CreateOrder("A coat"));

        var orders = await Host.GetAsJson<Order[]>("/orders");
        var order = orders!.Single();

        (await Host.GetAsJson<Order>($"/orders/{order.Id}"))!.Description.ShouldBe("A coat");

        await Host.Scenario(x =>
        {
            x.Get.Url($"/orders/{Guid.NewGuid()}");
            x.StatusCodeShouldBe(404);
        });
    }
}
