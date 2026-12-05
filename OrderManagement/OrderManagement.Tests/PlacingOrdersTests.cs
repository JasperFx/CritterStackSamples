using System.Net.Http.Json;
using Alba;
using JasperFx.Core;
using Marten;
using Messages;
using Orders.Credit;
using Orders.PurchaseOrders;
using RetailClient.Shopping;
using Wolverine;
using Wolverine.Tracking;

namespace OrderManagement.Tests;

[Collection(nameof(AppCollection))]
public class PlacingOrdersTests(AppFixture fixture)
{
    private IAlbaHost Orders => fixture.Orders;
    private IAlbaHost RetailClient => fixture.RetailClient;

    // A customer of its own for each test, so credit reserved by one test doesn't leak into another
    private async Task<string> customerWithLimit(decimal limit)
    {
        var id = $"{Guid.NewGuid():N}@tempuri.org";
        await using var session = Orders.DocumentStore().LightweightSession();
        session.Store(new CustomerCredit { Id = id, Name = "Test Customer", Limit = limit });
        await session.SaveChangesAsync();
        return id;
    }

    // POST /orders to the retail client, and wait, across both services and RabbitMQ, until the
    // retail client hears the outcome of type T
    private async Task<OrderAccepted> placeOrder<T>(string customerId, decimal amount)
    {
        OrderAccepted? accepted = null;

        await RetailClient.TrackActivity()
            .AlsoTrack(Orders)
            .IncludeExternalTransports()
            .Timeout(30.Seconds())
            .WaitForMessageToBeReceivedAt<T>(RetailClient)
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(async _ =>
            {
                var result = await RetailClient.Scenario(x =>
                {
                    x.Post.Json(new OrderRequest(customerId, amount)).ToUrl("/orders");
                    x.StatusCodeShouldBeOk();
                });

                accepted = await result.ReadAsJsonAsync<OrderAccepted>();
            }));

        return accepted!;
    }

    [Fact]
    public async Task an_order_within_the_credit_limit_is_approved()
    {
        var customer = await customerWithLimit(5_000m);

        var accepted = await placeOrder<OrderApproved>(customer, 1_200m);

        // What the retail client knows
        var status = await RetailClient.GetAsJson<OrderStatus>($"/orders/{accepted.OrderId}");
        status!.Status.ShouldBe("Approved");

        // What the Orders service recorded
        var order = await Orders.GetAsJson<PurchaseOrder>($"/orders/{accepted.OrderId}");
        order!.Status.ShouldBe("Approved");
        order.Amount.ShouldBe(1_200m);

        await using var session = Orders.DocumentStore().QuerySession();
        (await session.LoadAsync<CustomerCredit>(customer, TestContext.Current.CancellationToken))!.Reserved.ShouldBe(1_200m);
        (await session.LoadAsync<Order>(accepted.OrderId, TestContext.Current.CancellationToken)).ShouldBeNull("The saga is finished, so it is deleted");
    }

    [Fact]
    public async Task an_order_over_the_credit_limit_is_rejected()
    {
        var customer = await customerWithLimit(1_000m);

        var accepted = await placeOrder<OrderRejected>(customer, 1_500m);

        var status = await RetailClient.GetAsJson<OrderStatus>($"/orders/{accepted.OrderId}");
        status!.Status.ShouldBe("Rejected");
        status.Reason.ShouldBe("Only 1000 of 1000 credit left");

        var order = await Orders.GetAsJson<PurchaseOrder>($"/orders/{accepted.OrderId}");
        order!.Status.ShouldBe("Rejected");

        await using var session = Orders.DocumentStore().QuerySession();
        (await session.LoadAsync<CustomerCredit>(customer, TestContext.Current.CancellationToken))!.Reserved.ShouldBe(0m);
    }

    [Fact]
    public async Task credit_is_used_up_order_by_order()
    {
        var customer = await customerWithLimit(2_000m);

        await placeOrder<OrderApproved>(customer, 1_500m);
        var second = await placeOrder<OrderRejected>(customer, 1_000m);

        var order = await Orders.GetAsJson<PurchaseOrder>($"/orders/{second.OrderId}");
        order!.RejectionReason.ShouldBe("Only 500 of 2000 credit left");
    }

    [Fact]
    public async Task an_unknown_customer_is_rejected()
    {
        var accepted = await placeOrder<OrderRejected>("nobody@tempuri.org", 10m);

        var order = await Orders.GetAsJson<PurchaseOrder>($"/orders/{accepted.OrderId}");
        order!.RejectionReason.ShouldBe("Unknown customer");
    }
}
