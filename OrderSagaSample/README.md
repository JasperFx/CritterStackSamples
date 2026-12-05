# Order Saga Sample

The smallest useful Wolverine saga: an `Order` that is started by a message, completed by another, and deleted by a
timeout if nobody completes it within a minute. Marten stores the saga as a document and is Wolverine's inbox and
outbox. This is the code behind the "Your First Saga" section of Wolverine's
[Sagas](https://wolverinefx.net/guide/durability/sagas.html) guide, and the
[Marten saga storage](https://wolverinefx.net/guide/durability/marten/sagas.html) page.

For bigger sagas (compensation, approvals, fan-out and fan-in, polling) see
[SagasVsDurableWorkflows](../SagasVsDurableWorkflows/).

## Packages and versions

| Package | Version |
|---------|---------|
| WolverineFx.Http.Marten (brings WolverineFx, WolverineFx.Http, WolverineFx.Marten and Marten) | 7.0.0-rc.5 |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.5 |
| Alba (tests) | 9.0.0 |
| xunit.v3 (tests) | 4.0.4 |

Everything targets `net10.0`, set once in [Directory.Build.props](Directory.Build.props).

## Running it

It needs PostgreSQL only. From the root of this repository:

```bash
docker compose up -d
cd OrderSagaSample/OrderSagaSample
dotnet run
```

The application creates the `order_saga_sample` database and its schema when it starts, and listens on
`http://localhost:5252`. Then:

```bash
# Start an order. 202 Accepted, with a Location header
curl -i -X POST http://localhost:5252/orders -H "Content-Type: application/json" -d '{"orderId":"order-1"}'

# Read the saga's state, or every order still in flight
curl http://localhost:5252/orders/order-1
curl http://localhost:5252/orders

# Complete it. The saga is deleted, so the GET above now answers 404
curl -X POST http://localhost:5252/orders/order-1/complete
```

Start another order and leave it alone for a minute: the log says `Applying timeout to order ...` and the order is
gone. Complete an order that isn't there and the log says `Tried to complete order ..., but it cannot be found`.

`dotnet run -- describe` and `dotnet run -- codegen preview` show Wolverine's view of the application, including the
code it generates around the saga.

## Testing it

From this folder, whose `global.json` puts `dotnet test` on Microsoft.Testing.Platform:

```bash
dotnet test --solution OrderSagaSample.slnx
```

[OrderSagaTests.cs](OrderSagaSample.Tests/OrderSagaTests.cs) drives the HTTP endpoints with Alba inside Wolverine
tracked sessions, so each test waits for the `StartOrder`, the saga and the scheduled timeout before it asserts. They
cover starting an order (and the timeout it schedules), completing one, the timeout deleting an order nobody
completed (time is moved on with `PlayScheduledMessagesAsync()`, no waiting), and `NotFound` for an order that
isn't there. `Order.Start()` is a pure function, so one test calls it with no host at all.

## Walkthrough

1. [Orders/OrderSaga.cs](OrderSagaSample/Orders/OrderSaga.cs) is the whole saga: the messages, the `OrderTimeout`
   that carries its own one minute delay by subclassing `TimeoutMessage`, `Start` returning the new saga with its
   timeout, `Handle` methods that call `MarkCompleted()`, and a `NotFound` for a `CompleteOrder` that arrives after
   the saga is gone. A `TimeoutMessage` needs no `NotFound`: one that arrives late is dropped quietly.
2. [Orders/OrderEndpoints.cs](OrderSagaSample/Orders/OrderEndpoints.cs) is the HTTP surface. Starting and
   completing an order cascade a message rather than touching the saga, so the saga's own methods do the work. Reading
   its state is `[Entity]` (a load by id) and `[All]`, since the saga is just a Marten document.
3. [Program.cs](OrderSagaSample/Program.cs): `AddMarten().IntegrateWithWolverine()` is all the saga storage takes.
4. [OrderSagaSample.Tests/AppFixture.cs](OrderSagaSample.Tests/AppFixture.cs) shares one Alba host and starts from a
   clean database, scheduled messages included.

## Documentation snippets

Wolverine's docs quote this sample through these regions, all kept with their original names:

| Region | File |
|--------|------|
| `sample_bootstrapping_order_saga_sample` | [Program.cs](OrderSagaSample/Program.cs) |
| `sample_order_saga`, `sample_ordertimeout`, `sample_starting_a_saga_inside_a_handler`, `sample_using_saga_mark_completed`, `sample_handling_a_timeout_message`, `sample_using_not_found` | [Orders/OrderSaga.cs](OrderSagaSample/Orders/OrderSaga.cs) |

## Where it came from

Moved from [`src/Samples/OrderSagaSample`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/OrderSagaSample)
in JasperFx/wolverine. The saga itself is unchanged. The Minimal API lambdas that called `IMessageBus.InvokeAsync()`
became Wolverine.HTTP endpoints, the application now creates its own database, and it has tests.
