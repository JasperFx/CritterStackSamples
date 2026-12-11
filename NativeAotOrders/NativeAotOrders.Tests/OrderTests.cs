using Alba;
using Marten;
using Microsoft.AspNetCore.Mvc;
using NativeAotOrders.Orders;
using Wolverine.Http;
using Wolverine.Tracking;

namespace NativeAotOrders.Tests;

[Collection(nameof(AppCollection))]
public class OrderTests(AppFixture fixture)
{
    private IAlbaHost Host => fixture.Host;

    private async Task<Guid> PlaceOrder(string customer = "Ada", decimal total = 42.5m)
    {
        var result = await Host.Scenario(x =>
        {
            x.Post.Json(new PlaceOrder(customer, total)).ToUrl("/orders");
            x.StatusCodeShouldBe(201);
        });

        return (await result.ReadAsJsonAsync<CreationResponse<Guid>>())!.Value;
    }

    [Fact]
    public async Task placing_an_order_starts_its_stream()
    {
        var id = await PlaceOrder();

        var order = await Host.GetAsJson<Order>($"/orders/{id}");
        order!.Customer.ShouldBe("Ada");
        order.Total.ShouldBe(42.5m);
        order.Shipped.ShouldBeFalse();
    }

    [Fact]
    public async Task an_invalid_order_is_refused_with_its_messages()
    {
        var result = await Host.Scenario(x =>
        {
            x.Post.Json(new PlaceOrder("", 0)).ToUrl("/orders");
            x.StatusCodeShouldBe(400);
        });

        var body = await result.ReadAsTextAsync();
        body.ShouldContain("Customer is required");
        body.ShouldContain("Total must be more than zero");
    }

    [Fact]
    public async Task shipping_an_order_notifies_the_customer()
    {
        var id = await PlaceOrder();

        // Waits for the cascaded NotifyCustomer message to be handled on its durable local queue
        await Host.ExecuteAndWaitAsync(async () =>
        {
            await Host.Scenario(x =>
            {
                x.Post.Url($"/orders/{id}/ship");
                x.StatusCodeShouldBe(202);
            });
        });

        (await Host.GetAsJson<Order>($"/orders/{id}"))!.Shipped.ShouldBeTrue();

        await using var session = Host.DocumentStore().QuerySession();
        (await session.LoadAsync<ShipmentNotice>(id, TestContext.Current.CancellationToken))!.Customer.ShouldBe("Ada");
    }

    [Fact]
    public async Task an_order_ships_only_once()
    {
        var id = await PlaceOrder();
        await Host.ExecuteAndWaitAsync(async () => { await Host.Scenario(x => x.Post.Url($"/orders/{id}/ship")); });

        var result = await Host.Scenario(x =>
        {
            x.Post.Url($"/orders/{id}/ship");
            x.StatusCodeShouldBe(409);
        });

        (await result.ReadAsJsonAsync<ProblemDetails>())!.Detail.ShouldBe("The order has already shipped");
    }
}
