#region sample_order_chain_client_kicks_off_chain

using Grpc.Core;
using Grpc.Net.Client;
using OrderChainWithGrpc.Contracts;
using ProtoBuf.Grpc;
using ProtoBuf.Grpc.Client;

// The OrderClient is deliberately a plain grpc-dotnet caller, not a Wolverine client: it stands for any
// external caller. The Wolverine plumbing is between the OrderServer and the InventoryServer
var serverUrl = args.Length > 0 ? args[0] : "http://localhost:5006";
using var channel = GrpcChannel.ForAddress(serverUrl);
var orders = channel.CreateGrpcService<IOrderService>();

// The tenant this caller works for. The OrderServer reads it from this header
var asTenant = new CallContext(new CallOptions(new Metadata { { "tenant-id", "acme" } }));

Console.WriteLine("OrderChainWithGrpc: external caller -> OrderServer -> InventoryServer");
Console.WriteLine("=====================================================================");
Console.WriteLine();

// Success: the correlation id in the OrderServer's message context is stamped on the call to the
// InventoryServer, lands in the InventoryServer's message context, and comes back on the reply
Console.WriteLine("-> PlaceOrder(Sku=ABC-123, Quantity=2)");
var accepted = await orders.PlaceOrder(new PlaceOrder { Sku = "ABC-123", Quantity = 2 }, asTenant);
Console.WriteLine($"   Reservation:                   {accepted.ReservationId}");
Console.WriteLine($"   Correlation id at OrderServer: {accepted.CorrelationIdAtOrderServer}");
Console.WriteLine($"   ... and at InventoryServer:    {accepted.CorrelationIdAtInventoryServer}");
Console.WriteLine($"   Tenant id at InventoryServer:  {accepted.TenantIdAtInventoryServer}");
Console.WriteLine();

// Failure: the InventoryServer throws KeyNotFoundException, which goes over the wire as NotFound. The
// OrderServer's typed client turns it back into a KeyNotFoundException in PlaceOrderHandler, and the
// OrderServer maps that to NotFound again for this caller. Nobody wrote code to translate between them
Console.WriteLine("-> PlaceOrder(Sku=UNKNOWN, Quantity=1)  (expected: NotFound)");
try
{
    await orders.PlaceOrder(new PlaceOrder { Sku = "UNKNOWN", Quantity = 1 }, asTenant);
    Console.WriteLine("   (unexpected: call succeeded)");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
{
    Console.WriteLine($"   NotFound from OrderServer: {ex.Status.Detail}");
}

#endregion
