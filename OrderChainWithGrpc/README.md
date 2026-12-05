# OrderChainWithGrpc

Two Wolverine services chained over gRPC, with an external caller in front:

```
OrderClient  ->  OrderServer  ->  InventoryServer
(any caller)     (Wolverine)      (Wolverine)
```

The OrderServer's handler takes `IInventoryService` as a parameter and calls it like any other collaborator.
`AddWolverineGrpcClient<IInventoryService>()` is the only gRPC client code in the OrderServer, and it buys two
things nobody has to write:

1. **Envelope identifiers cross the hop.** The InventoryServer's handler sees the OrderServer's correlation id
   and tenant id in its own `IMessageContext`, and echoes them back so the caller can check.
2. **Exceptions keep their type.** The InventoryServer throws `KeyNotFoundException`; it travels as `NotFound`;
   the OrderServer's typed client turns it back into a `KeyNotFoundException` in the handler; the OrderServer
   maps that to `NotFound` again for the external caller.

It goes with the [gRPC samples](https://wolverine.netlify.app/guide/grpc/samples#orderchainwithgrpc) and
[Typed gRPC Clients](https://wolverine.netlify.app/guide/grpc/client) pages of the Wolverine docs.

## Packages and versions

| Package | Version | Used by |
|---------|---------|---------|
| WolverineFx.Grpc | 7.0.0-rc.5 | InventoryServer, OrderServer |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.5 | InventoryServer, OrderServer |
| protobuf-net.Grpc | 1.2.2 | Contracts, OrderClient |
| Grpc.Net.Client | 2.76.0 | OrderClient, tests |
| Alba | 9.0.0 | tests |
| xunit.v3 | 4.0.4 | tests |

All versions are set in [Directory.Build.props](Directory.Build.props). The sample targets `net10.0`.

## Running it

No docker-compose services are needed. Use three terminals, all in this folder, and start from the bottom of
the chain.

```bash
# terminal 1: the downstream, on plain HTTP/2 at http://localhost:5007
dotnet run --project InventoryServer

# terminal 2: the upstream, on plain HTTP/2 at http://localhost:5006
dotnet run --project OrderServer

# terminal 3: the external caller
dotnet run --project OrderClient
```

The client prints (the ids differ every run):

```
OrderChainWithGrpc: external caller -> OrderServer -> InventoryServer
=====================================================================

-> PlaceOrder(Sku=ABC-123, Quantity=2)
   Reservation:                   c48662b5a549443da597d780dc6e5032
   Correlation id at OrderServer: 703f9d0cb627fc93a924b05fd45af52d
   ... and at InventoryServer:    703f9d0cb627fc93a924b05fd45af52d
   Tenant id at InventoryServer:  acme

-> PlaceOrder(Sku=UNKNOWN, Quantity=1)  (expected: NotFound)
   NotFound from OrderServer: SKU 'UNKNOWN' is not stocked
```

The OrderServer finds the InventoryServer through `InventoryServer:Url` in `OrderServer/appsettings.json`.

## Testing it

```bash
dotnet test --solution OrderChainWithGrpc.slnx
```

The tests run both servers in process, each on ASP.NET Core's TestServer, with the OrderServer's typed client
pointed at the InventoryServer's in-memory handler; everything else about the client, its interceptors included,
is what runs for real. The test plays the external caller over a real `GrpcChannel` and checks the reservation,
that the correlation id is the same on both hops, that the caller's tenant arrives at the InventoryServer, that
an unknown SKU comes back as `NotFound`, and that the typed client itself throws `KeyNotFoundException`.

## Walkthrough

1. [Contracts/Contracts.cs](Contracts/Contracts.cs): both `[ServiceContract]` interfaces and their messages.
2. [OrderServer/Program.cs](OrderServer/Program.cs): `AddWolverineGrpcClient<IInventoryService>()` (docs region
   `sample_order_chain_add_wolverine_grpc_client`), and tenant detection from a `tenant-id` header.
3. [OrderServer/PlaceOrderHandler.cs](OrderServer/PlaceOrderHandler.cs): the handler that calls the downstream
   service as a plain method parameter.
4. [InventoryServer/ReserveStockHandler.cs](InventoryServer/ReserveStockHandler.cs): reads the correlation id,
   tenant id and parent id that arrived with the call, and throws for an unknown SKU.
5. [InventoryServer/Program.cs](InventoryServer/Program.cs): `TrustTenantIdHeader = true`. Since Wolverine 7 a
   server ignores a caller's `tenant-id` header unless told to trust it; here the only caller is our own
   OrderServer.
6. [OrderClient/Program.cs](OrderClient/Program.cs): a plain grpc-dotnet caller, nothing from Wolverine (docs
   region `sample_order_chain_client_kicks_off_chain`).
7. [OrderChainWithGrpc.Tests/AppFixture.cs](OrderChainWithGrpc.Tests/AppFixture.cs): two Wolverine hosts in one
   test process, chained through TestServer.

## Where it came from

Moved from [`src/Samples/OrderChainWithGrpc`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/OrderChainWithGrpc)
in JasperFx/wolverine, with both docs regions kept. What changed on the way: the reply now carries the
correlation id from each hop (it used to carry only the downstream's, named `CorrelationIdSeenAtBothHops`), so
"the same on both hops" is something you can see and the tests check; the OrderServer detects the caller's
tenant from a `tenant-id` header and the client sends one, so the tenant propagation that the InventoryServer's
`TrustTenantIdHeader` setting was there for is actually exercised; the InventoryServer's address moved into
configuration; WolverineFx 7 packages from nuget.org in place of project references; and tests added.
