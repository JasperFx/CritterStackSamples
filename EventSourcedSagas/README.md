# Event-Sourced Sagas

Wolverine 7's event-sourced sagas: a saga whose state is its own event stream instead of a stored document. The
`OrderFulfillment` process manager is one class whose `Start`, `Handle` and `Compensate` methods return events (appended
to the saga's stream) and messages (sent through the outbox), and Wolverine keeps it as an Inline snapshot of that
stream. The same saga classes run on all three Critter Stack event stores: Marten, Polecat and Fisher. This is the code
behind Wolverine's [Event-Sourced Sagas](https://wolverinefx.net/guide/durability/event-sourced-sagas.html) page.

## Packages and versions

| Package | Version |
|---------|---------|
| WolverineFx.Http.Marten (brings WolverineFx, WolverineFx.Http, WolverineFx.Marten and Marten 10) | 7.0.0-rc.5 |
| WolverineFx.Polecat (brings Polecat 6) | 7.0.0-rc.5 |
| WolverineFx.Fisher (brings Fisher 2) | 7.0.0-rc.5 |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.5 |
| Bobcat, Bobcat.Xunit, Bobcat.Generators (specs) | 1.3.2 |
| WolverineFx.Bobcat (specs) | 7.0.0-rc.5 |
| Alba (specs) | 9.0.0 |
| xunit.v3 (specs) | 4.0.4 |

Everything targets `net10.0`, set once in [Directory.Build.props](Directory.Build.props).

## Running it

`EventStore` in [appsettings.json](EventSourcedSagas/appsettings.json) picks the event store: `Marten` (the default),
`Polecat` or `Fisher`. On Marten it needs PostgreSQL only. From the root of this repository:

```bash
docker compose up -d
cd EventSourcedSagas/EventSourcedSagas
dotnet run
```

The application creates the `event_sourced_sagas` database and its schemas when it starts, and listens on
`http://localhost:5231`. Then:

```bash
# Start an order fulfillment. 202 Accepted, with a Location header
curl -i -X POST http://localhost:5231/fulfillments -H "Content-Type: application/json" \
  -d '{"orderFulfillmentId":"8d1f3c52-6a0e-4b8e-9c71-2f5a4d6e7b10","customerId":"3c0a8d8e-1d4b-4a8e-9a55-6a8e0f3f9b21","totalAmount":100}'

# Pay for it, and read the saga back: IsPaid is true and Version is 2, one event per message
curl -X POST http://localhost:5231/fulfillments/8d1f3c52-6a0e-4b8e-9c71-2f5a4d6e7b10/payments \
  -H "Content-Type: application/json" -d '{"amount":100}'
curl http://localhost:5231/fulfillments/8d1f3c52-6a0e-4b8e-9c71-2f5a4d6e7b10

# A wrong amount is a terminal failure: compensated at once with a RefundIssued event and a RefundPayment message
curl -X POST http://localhost:5231/fulfillments/8d1f3c52-6a0e-4b8e-9c71-2f5a4d6e7b10/payments \
  -H "Content-Type: application/json" -d '{"amount":90}'
```

Leave a fulfillment unpaid for 15 minutes and its `PaymentTimeout` cancels it. The support tickets
(`POST /tickets`, `POST /tickets/{id}/close`) and returns (`POST /returns`, `/returns/{id}/received`,
`/returns/{id}/refund`) work the same way.

To run on the other stores, start SQL Server (`docker compose up -d sqlserver`) and use the `Polecat` launch profile,
or use the `Fisher` profile, which needs nothing (it writes `event_sourced_sagas.db` next to the project):

```bash
dotnet run --launch-profile Polecat
dotnet run --launch-profile Fisher
```

`dotnet run -- saga-flow` draws each saga with the events each method appends next to the messages it sends.

## Testing it

```bash
dotnet test --solution EventSourcedSagas.slnx
```

The tests need PostgreSQL and SQL Server (`docker compose up -d postgresql sqlserver`); Fisher runs on a temporary
SQLite file. They are [Bobcat](https://wolverinefx.net/guide/testing-with-bobcat.html) specifications: xUnit test
methods that arrange the saga's stream with `GivenEvents<TSaga>()`, act with `WhenReceived()`, and assert the events
appended, the messages sent and the saga's state, rendered as Given / When / Then. One
[fixture](EventSourcedSagas.Specs/FulfillmentServices.cs) starts the application once per event store with Alba, so the
store-sensitive specifications run on Marten, Polecat and Fisher ([StoreParity.cs](EventSourcedSagas.Specs/Specs/StoreParity.cs)).
They cover starting from events alone, `StartOrHandle`, continuing from the stream, completion by `SagaCompleted` or
`MarkCompleted()`, late messages and `NotFound`, the payment timeout, compensation recorded as Wolverine's own events
(including a compensation that fails and one that meets a concurrent append), retention and archiving, history and
time travel, `Evolve()`, the Inline snapshot, and a saga kept in an ancillary Marten store.
[HttpEndpoints.cs](EventSourcedSagas.Specs/HttpEndpoints.cs) drives the HTTP endpoints with Alba.

## Walkthrough

1. [Fulfillment/OrderFulfillment.cs](EventSourcedSagas/Fulfillment/OrderFulfillment.cs) is the saga: `Start` returns
   events and a timeout, never the saga; `Handle` returns events; `SagaCompleted` (returned, or appended by
   `MarkCompleted()`) completes it; `NotFound` answers a shipment for a closed order; `Compensate` returns events and
   messages; `Apply` methods rebuild the state.
2. [Fulfillment/Messages.cs](EventSourcedSagas/Fulfillment/Messages.cs) has the messages in, the events, the messages
   out, and the two ways a payment fails: retried then compensated, or `[TerminalFailure]` and compensated at once.
3. [Support/SupportTicket.cs](EventSourcedSagas/Support/SupportTicket.cs): a saga with no business event for its end,
   archived as soon as it completes with `[ArchiveWhenCompleted]`.
4. [Returns/ReturnRequest.cs](EventSourcedSagas/Returns/ReturnRequest.cs): the same kind of saga with one `Evolve()`
   method instead of `Apply` methods.
5. [GiftCards/GiftCard.cs](EventSourcedSagas/GiftCards/GiftCard.cs): a saga kept in an ancillary Marten store,
   named with `[MartenStore]`. Only there when the application runs on Marten.
6. [Fulfillment/FulfillmentEndpoints.cs](EventSourcedSagas/Fulfillment/FulfillmentEndpoints.cs): the HTTP surface.
   Each POST cascades a message to the saga; the GET reads the saga with `[ReadModel]`, the store-neutral
   `FetchLatest()`.
7. [Program.cs](EventSourcedSagas/Program.cs): the three event stores, `IntegrateWithWolverine()`, durable local queues,
   and retention of completed sagas. There is no saga registration: Wolverine registers each event-sourced saga as an
   Inline snapshot itself.

## Documentation snippets

Wolverine's docs quote this sample through these regions, all kept with their original names:

| Region | File |
|--------|------|
| `sample_event_sourced_saga` | [Fulfillment/OrderFulfillment.cs](EventSourcedSagas/Fulfillment/OrderFulfillment.cs) |
| `sample_event_sourced_saga_completed_by_MarkCompleted` | [Support/SupportTicket.cs](EventSourcedSagas/Support/SupportTicket.cs) |
| `sample_event_sourced_saga_with_evolve` | [Returns/ReturnRequest.cs](EventSourcedSagas/Returns/ReturnRequest.cs) |

## Where it came from

Moved from [`src/Samples/EventSourcedSagas`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/EventSourcedSagas)
in JasperFx/wolverine, where it was a specification project only: hosts built by hand per store, and specifications
written while the feature was built. Here it is an application with HTTP endpoints and a `dotnet run`, and the
specifications drive that application. The sagas are unchanged. Not moved here, because they check the framework rather than
show a reader how to use it (they belong with Wolverine's own tests): the startup refusals of an `int` id, a mismatched string id
and an Async snapshot; a saga the application registers as a Live aggregation; an ancillary Polecat store; the
translation of a lost start race; and completing a saga from outside its handlers through `ISagaStoreDiagnostics`.
