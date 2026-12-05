using Alba;
using JasperFx.Core;
using SagaFaults.Inventory;
using SagaFaults.Orders;
using Wolverine;
using Wolverine.Tracking;

namespace SagaFaults.Specs;

// The two services over HTTP, end to end: put stock on inventory's shelf, place an order with the orders service, and
// read the order back. The tracked session follows the messages through both services before the test reads anything
[Collection(nameof(CompensationCollection))]
public class placing_an_order_over_http(CompensationServices services) : IAsyncLifetime
{
    private readonly Guid _orderId = Guid.NewGuid();
    private readonly string _sku = $"widget-{Guid.NewGuid():N}";

    public async ValueTask InitializeAsync() => await services.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private Task stock(int available) => services.Inventory.Scenario(x =>
    {
        x.Put.Json(new StockLevel(available)).ToUrl($"/stock/{_sku}");
        x.StatusCodeShouldBe(204);
    });

    private Task<ITrackedSession> placeOrder()
        => services.Orders.TrackActivity().AlsoTrack(services.Inventory).Timeout(30.Seconds())
            .DoNotAssertOnExceptionsDetected()
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(_ => services.Orders.Scenario(x =>
            {
                x.Post.Json(new PlaceOrder(_orderId, _sku, 2, 100m)).ToUrl("/orders");
                x.StatusCodeShouldBe(202);
            })));

    private async Task<OrderStatus> order() => (await services.Orders.GetAsJson<OrderStatus>($"/orders/{_orderId}"))!;

    [Fact]
    public async Task an_order_in_stock_reserves_its_inventory()
    {
        await stock(5);

        await placeOrder();

        var order = await this.order();
        order.InventoryReserved.ShouldBeTrue();
        order.Status.ShouldBe(SagaStatus.Active);

        var item = await services.Inventory.GetAsJson<StockItem>($"/stock/{_sku}");
        item!.Available.ShouldBe(3);
    }

    [Fact]
    public async Task an_order_out_of_stock_is_compensated()
    {
        await stock(1);

        var session = await placeOrder();

        session.Sent.SingleMessage<NotifyCustomer>().Message.ShouldBe($"{_sku} is out of stock");

        var order = await this.order();
        order.InventoryReserved.ShouldBeFalse();
        order.Status.ShouldBe(SagaStatus.Compensated);
        order.CompensatedFailures.ShouldBe([typeof(OutOfStockException).FullName!]);
    }
}
