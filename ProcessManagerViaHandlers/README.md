# Process Manager via Handlers

The **process manager** pattern built from plain Wolverine handlers and a Marten event stream, with no `Saga` base
class. An order fulfillment process waits for three things that can arrive in any order (payment confirmed, items
reserved, shipment confirmed) and completes when it has all three; a scheduled payment timeout cancels it if the money
never comes, and a cancel command can stop it at any point. The process state is an event-sourced aggregate, so its
whole history is kept. This is the worked example of Wolverine's
[Process Manager via Handlers](https://wolverinefx.net/guide/durability/marten/process-manager-via-handlers.html) guide.

The pattern is composed from:

- `MartenOps.StartStream<T>`, which starts the event stream that backs the process state
- `[AggregateHandler]`, which loads the current state via `FetchForWriting`, appends the returned events and saves,
  in one transaction
- `OutgoingMessages.Delay`, which schedules the `PaymentTimeout` self-message
- terminal and idempotency guards (`yield break`) at the top of each continue handler

## Packages and versions

| Package | Version |
|---------|---------|
| WolverineFx.Http.Marten (brings WolverineFx, WolverineFx.Http, WolverineFx.Marten and Marten) | 7.0.0-rc.6 |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.6 |
| WolverineFx.Bobcat, Bobcat.Xunit, Bobcat.Generators (tests) | 7.0.0-rc.6, 1.3.3 |
| Alba (tests) | 9.0.0 |
| xunit.v3 (tests) | 4.0.4 |

Everything targets `net10.0`, set once in [Directory.Build.props](Directory.Build.props).

## Running it

It needs PostgreSQL only. From the root of this repository:

```bash
docker compose up -d
cd ProcessManagerViaHandlers/ProcessManagerViaHandlers
dotnet run
```

The application creates the `process_manager_via_handlers` database and its schema when it starts, and listens on
`http://localhost:5253`. In a real system the payment, warehouse and shipping events would arrive from other services
over a broker; here a few HTTP endpoints stand in for those services, and land on exactly the same handlers:

```bash
ID=$(uuidgen)
curl -X POST http://localhost:5253/orders/start -H "Content-Type: application/json" \
  -d "{\"orderFulfillmentStateId\":\"$ID\",\"customerId\":\"$(uuidgen)\",\"totalAmount\":99.99}"

curl -X POST "http://localhost:5253/orders/$ID/payment?amount=99.99"
curl -X POST "http://localhost:5253/orders/$ID/reservation"
curl http://localhost:5253/orders/$ID          # in flight: two of the three gates
curl -X POST "http://localhost:5253/orders/$ID/shipment?trackingNumber=1Z999"
curl http://localhost:5253/orders/$ID          # "isCompleted": true

# Or stop one part way
curl -X POST "http://localhost:5253/orders/$ID/cancel?reason=Out%20of%20stock"
```

Start a process and leave it for fifteen minutes, and the `PaymentTimeout` cancels it. Local queues are durable
(Marten's inbox), so the timer survives a restart.

## Testing it

From this folder, whose `global.json` puts `dotnet test` on Microsoft.Testing.Platform:

```bash
dotnet test --solution ProcessManagerViaHandlers.slnx
```

Three styles of test, 32 in all:

- **Pure functions** ([HandlerUnitTests.cs](ProcessManagerViaHandlers.Tests/OrderFulfillment/HandlerUnitTests.cs)):
  every continue handler is a static method over plain inputs, so the tests build the state with an object
  initializer and assert on the events returned. No host, no Marten, no async.
- **Integration tests** with tracked sessions (`when_starting_a_fulfillment.cs`, `when_completing_a_fulfillment.cs`,
  `when_cancelling_a_fulfillment.cs`, `when_payment_times_out.cs`), and the HTTP endpoints through Alba
  (`OrderFulfillmentEndpointTests.cs`). The timeout tests don't wait fifteen minutes or poll: the session that started
  the process saw the `PaymentTimeout` scheduled, and `PlayScheduledMessagesAsync()` delivers it straight away and
  waits for its handler.
- **Bobcat specifications** ([OrderFulfillmentSpecs.cs](ProcessManagerViaHandlers.Tests/OrderFulfillment/OrderFulfillmentSpecs.cs)):
  the same rules as Given events / When a message is received / Then these events (or none), which is the shape most
  of this process's behaviour has.

[IntegrationContext.cs](ProcessManagerViaHandlers.Tests/IntegrationContext.cs) is the Alba bootstrap. Two settings
matter for test reliability: `services.MartenDaemonModeIsSolo()` and `services.RunWolverineInSoloMode()`. Each test
starts from an empty database with nothing left scheduled.

## Walkthrough

Read the [OrderFulfillment](ProcessManagerViaHandlers/OrderFulfillment/) folder in this order:

1. [OrderFulfillmentState.cs](ProcessManagerViaHandlers/OrderFulfillment/OrderFulfillmentState.cs): the process
   state, its `Apply` methods and the `IsTerminal` helper every handler guards on.
2. [Events.cs](ProcessManagerViaHandlers/OrderFulfillment/Events.cs) and
   [Commands.cs](ProcessManagerViaHandlers/OrderFulfillment/Commands.cs): the facts and the imperatives. Each carries
   the stream id as `OrderFulfillmentStateId`, the `{AggregateTypeName}Id` convention, so no attribute is needed.
3. [Handlers/StartOrderFulfillmentHandler.cs](ProcessManagerViaHandlers/OrderFulfillment/Handlers/StartOrderFulfillmentHandler.cs):
   a plain handler, not an `[AggregateHandler]`, returning the new stream and the scheduled timeout.
4. [Handlers/PaymentConfirmedHandler.cs](ProcessManagerViaHandlers/OrderFulfillment/Handlers/PaymentConfirmedHandler.cs)
   and its two siblings: the terminal guard, the idempotency guard, the fact, and completion when the other two gates
   are already satisfied.
5. [Handlers/CancelOrderFulfillmentHandler.cs](ProcessManagerViaHandlers/OrderFulfillment/Handlers/CancelOrderFulfillmentHandler.cs)
   and [Handlers/PaymentTimeoutHandler.cs](ProcessManagerViaHandlers/OrderFulfillment/Handlers/PaymentTimeoutHandler.cs):
   the compensating path. The timeout is never cancelled; the state decides whether it does anything.
6. [Program.cs](ProcessManagerViaHandlers/Program.cs): the inline snapshot that makes the idempotency guards work,
   `AutoApplyTransactions()`, and durable local queues.

Wolverine 7's [event-sourced sagas](https://wolverinefx.net/guide/durability/event-sourced-sagas.html) give you the
same audit trail with one class per process; the guide compares the two.

## Where it came from

Moved from [`src/Samples/ProcessManagerViaHandlers`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/ProcessManagerViaHandlers)
in JasperFx/wolverine. The process itself is unchanged. What changed:

- The Minimal API lambda that called `IMessageBus.InvokeAsync()` is now Wolverine.HTTP endpoints, with a `GET` for the
  process state and stand-in endpoints for the other services.
- `StartOrderFulfillment` lost its optional `PaymentTimeoutWindow`, which existed only so the tests could wait a
  second instead of fifteen minutes. The tests now play the scheduled timeout with `PlayScheduledMessagesAsync()`, so
  the `WaitForCondition` polling helper and the `Task.Delay` observation window the guide describes are gone.
- Local queues are durable (`UseDurableLocalQueues()`), so every step, not just the scheduled timeout, is kept in
  Marten's inbox until it has been handled.
- The application creates its own `process_manager_via_handlers` database.
