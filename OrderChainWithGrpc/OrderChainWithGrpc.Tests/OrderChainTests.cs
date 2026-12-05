using Grpc.Core;
using Microsoft.Extensions.DependencyInjection;
using OrderChainWithGrpc.Contracts;
using ProtoBuf.Grpc;
using ProtoBuf.Grpc.Client;

namespace OrderChainWithGrpc.Tests;

[Collection(nameof(AppCollection))]
public class OrderChainTests(AppFixture fixture)
{
    // The external caller, as in OrderClient
    private readonly IOrderService _orders = fixture.Channel.CreateGrpcService<IOrderService>();

    private static CallContext AsTenant(string tenantId)
        => new(new CallOptions(new Metadata { { "tenant-id", tenantId } }));

    [Fact]
    public async Task an_order_reserves_stock_downstream()
    {
        var accepted = await _orders.PlaceOrder(new PlaceOrder { Sku = "ABC-123", Quantity = 2 });

        accepted.ReservationId.ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task the_correlation_id_crosses_the_hop()
    {
        var accepted = await _orders.PlaceOrder(new PlaceOrder { Sku = "ABC-123", Quantity = 2 });

        accepted.CorrelationIdAtOrderServer.ShouldNotBeNullOrEmpty();
        accepted.CorrelationIdAtInventoryServer.ShouldBe(accepted.CorrelationIdAtOrderServer);
    }

    [Fact]
    public async Task the_callers_tenant_crosses_the_hop()
    {
        var accepted = await _orders.PlaceOrder(new PlaceOrder { Sku = "ABC-123", Quantity = 2 }, AsTenant("acme"));

        accepted.TenantIdAtInventoryServer.ShouldBe("acme");
    }

    [Fact]
    public async Task a_downstream_exception_reaches_the_external_caller_as_not_found()
    {
        var ex = await Should.ThrowAsync<RpcException>(() =>
            _orders.PlaceOrder(new PlaceOrder { Sku = "UNKNOWN", Quantity = 1 }));

        ex.StatusCode.ShouldBe(StatusCode.NotFound);
        ex.Status.Detail.ShouldContain("SKU 'UNKNOWN' is not stocked");
    }

    [Fact]
    public async Task the_typed_client_rethrows_the_downstream_exception_as_its_dotnet_type()
    {
        // What PlaceOrderHandler sees: the typed client registered in the OrderServer turns the NotFound
        // status back into the KeyNotFoundException the InventoryServer threw
        using var scope = fixture.Orders.Services.CreateScope();
        var inventory = scope.ServiceProvider.GetRequiredService<IInventoryService>();

        var ex = await Should.ThrowAsync<KeyNotFoundException>(() =>
            inventory.Reserve(new ReserveStock { Sku = "UNKNOWN", Quantity = 1 }));

        ex.Message.ShouldContain("SKU 'UNKNOWN' is not stocked");
    }
}
