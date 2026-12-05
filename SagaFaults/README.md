# Saga Faults

An order saga across two services that hears about the steps it sent when they fail for good, and then compensates
them. The orders service runs the `Order` saga; the inventory service reserves stock and knows nothing about sagas.
When a `ReserveInventory` is dead-lettered in inventory, its `Fault<ReserveInventory>` comes back to the saga that sent
it, with no routing rule for the fault and with fault events off, because the saga asked for it. The saga either handles
the `Fault<T>` itself or declares `Compensate` methods, picked by the failed message and the exception type. The fault is
written in the same transaction as the dead letter, so a crash can't lose it, and the orders service records the
message history of every saga.

This is the code behind the "Hearing about failed steps", "Compensating failed steps" and "Recording a saga's message
history" sections of Wolverine's [Sagas](https://wolverinefx.net/guide/durability/sagas.html) guide, the "Sending a fault
back to the sender" section of [Error Handling](https://wolverinefx.net/guide/handlers/error-handling.html), and an
example for [Specifications with Bobcat](https://wolverinefx.net/guide/testing-with-bobcat.html).

## Packages and versions

| Package | Version |
|---------|---------|
| WolverineFx.Http.Marten (brings WolverineFx, WolverineFx.Http, WolverineFx.Marten and Marten 10) | 7.0.0-rc.5 |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.5 |
| WolverineFx (the shared messages project) | 7.0.0-rc.5 |
| Bobcat, Bobcat.Xunit, Bobcat.Generators (specs) | 1.3.2 |
| WolverineFx.Bobcat (specs) | 7.0.0-rc.5 |
| Alba (specs) | 9.0.0 |
| xunit.v3 (specs) | 4.0.4 |

Everything targets `net10.0`, set once in [Directory.Build.props](Directory.Build.props).

## Running it

It needs PostgreSQL only: the two services talk over Wolverine's TCP transport (orders listens on port 5341, inventory
on 5342; `Ports` in each `appsettings.json`), so there is no broker to start. Swap `ListenAtPort()` / `ToPort()` for your
broker's equivalents in a real system. From the root of this repository, in three terminals:

```bash
docker compose up -d

cd SagaFaults/Inventory && dotnet run     # http://localhost:5242
cd SagaFaults/Orders && dotnet run        # http://localhost:5241
```

Each service creates its schema in the `saga_faults` database when it starts. Then:

```bash
# Put five widgets on the shelf
curl -X PUT http://localhost:5242/stock/widget -H "Content-Type: application/json" -d '{"available":5}'

# Order two: the saga reserves them, and inventory has three left
curl -i -X POST http://localhost:5241/orders -H "Content-Type: application/json" \
  -d '{"orderId":"5f0c7c0e-2f4e-4b8a-9d0a-8f6b4c1e2a01","sku":"widget","quantity":2,"amount":100}'
curl http://localhost:5241/orders/5f0c7c0e-2f4e-4b8a-9d0a-8f6b4c1e2a01
curl http://localhost:5242/stock/widget

# Order ten: inventory throws OutOfStockException three times, dead-letters the ReserveInventory, and its fault comes
# back to the saga, which cancels the order and tells the customer. The order's status is Compensated
curl -i -X POST http://localhost:5241/orders -H "Content-Type: application/json" \
  -d '{"orderId":"5f0c7c0e-2f4e-4b8a-9d0a-8f6b4c1e2a02","sku":"widget","quantity":10,"amount":100}'
curl http://localhost:5241/orders/5f0c7c0e-2f4e-4b8a-9d0a-8f6b4c1e2a02

# A payment of the wrong amount is a terminal failure of the saga's own handler: refunded at once
curl -X POST http://localhost:5241/orders/5f0c7c0e-2f4e-4b8a-9d0a-8f6b4c1e2a01/payments \
  -H "Content-Type: application/json" -d '{"amount":90}'
```

`PUT /warehouse` with `{"offline":true}` makes every reservation fail with `WarehouseOfflineException`, which the
saga compensates with a refund instead. The orders service runs the compensating version of the saga by default; the
`Orders (fault handling)` launch profile (`dotnet run --launch-profile "Orders (fault handling)"`) runs the version that
handles `Fault<T>` itself, and also charges a card in its own service, declined above 1000.

## Testing it

```bash
dotnet test --solution SagaFaults.slnx
```

The tests need PostgreSQL. They are [Bobcat](https://wolverinefx.net/guide/testing-with-bobcat.html) specifications:
xUnit test methods that arrange the inventory's shelves, act with `WhenReceived()` in the orders service, and assert
what was dead-lettered where, which faults reached which service, and the saga's state and compensation status,
rendered as Given / When / Then. [TwoServices.cs](SagaFaults.Specs/TwoServices.cs) starts both services in the test
process with Alba, talking over TCP on free ports, and each fixture has a database of its own. The specifications cover
the fault going back to the saga (from another service and from its own), `FaultTo()` and `ReturnFaultToSender()` for a
sender outside any saga, the saga-id header for replies and faults with no saga id member, `IdNotProvided`,
compensation by failed message and exception type (including a `RemoteFailure<T>` matched through the exception's type
hierarchy, terminal failures, a compensation that fails, a concurrency conflict while compensating, and a saga that is
gone), the saga's message history, and durable faults that survive a crash right after the dead letter and a real
restart of the orders service. [HttpEndpoints.cs](SagaFaults.Specs/HttpEndpoints.cs) drives both services' HTTP
endpoints with Alba inside one tracked session.

## Walkthrough

1. [SagaFaults.Messages/InventoryContract.cs](SagaFaults.Messages/InventoryContract.cs): what inventory is asked to do,
   what it answers, and the exceptions it throws, shared by both services so the saga can name them.
2. [Inventory/Stock/InventoryService.cs](Inventory/Stock/InventoryService.cs): A-frame handlers (a `LoadAsync` that
   throws when there is no stock, a pure `Handle` that returns the reply and an `IStorageAction`) and the endpoints for
   putting stock on the shelf.
3. [Inventory/Program.cs](Inventory/Program.cs): retries, then dead letters to the durable store. Fault events stay off.
4. [Orders/Orders/FaultHandlingOrder.cs](Orders/Orders/FaultHandlingOrder.cs): the saga that hears about its failed steps
   with `Handle(Fault<T>)`, and `IdNotProvided` for a fault or reply that belongs to no saga.
5. [Orders/Orders/CompensatingOrder.cs](Orders/Orders/CompensatingOrder.cs): the same saga with `Compensate` methods,
   on `CompensatingSaga` for its compensation status and log.
6. [Orders/Program.cs](Orders/Program.cs): durable inbox, outbox and local queues, saga history, and `Orders:Saga`,
   which picks the version of the saga the service runs.
7. [SagaFaults.Specs/Specs](SagaFaults.Specs/Specs/): the specifications, one file per section of the docs.

Both `Program` classes are written out with a `Main` method rather than as top-level statements, which would make both
of them the global `Program` class, and the specifications start both services in one process.

## Documentation snippets

Wolverine's docs quote this sample through these regions, all kept with their original names:

| Region | File |
|--------|------|
| `sample_saga_that_hears_about_its_failed_steps` | [Orders/Orders/FaultHandlingOrder.cs](Orders/Orders/FaultHandlingOrder.cs) |
| `sample_saga_that_compensates` | [Orders/Orders/CompensatingOrder.cs](Orders/Orders/CompensatingOrder.cs) |
| `sample_record_saga_history_for_every_saga` | [Orders/Program.cs](Orders/Program.cs) |
| `sample_fault_to_an_address`, `sample_return_fault_to_sender` | [SagaFaults.Specs/Specs/FaultsGoBackToTheSender.cs](SagaFaults.Specs/Specs/FaultsGoBackToTheSender.cs) |

## Where it came from

Moved from [`src/Samples/SagaFaults`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/SagaFaults) in
JasperFx/wolverine, where it was a specification project only: two hosts built by hand inside the test project, with
the saga and the inventory service's code beside the specifications. Here the orders and inventory services are
applications of their own with HTTP endpoints and a `dotnet run`, sharing a messages project, and the specifications
drive those applications. The sagas are unchanged. The inventory handlers became A-frame handlers that return an
`IStorageAction` instead of writing through an `IDocumentSession`. `RecordSagaHistory()` moved from a test fixture into
the orders service's `Program.cs`, and the orders service always uses durable local queues and inferred message
grouping, which the original turned on per fixture.
