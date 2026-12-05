# Wolverine as a mediator, and as a command bus

Wolverine in an ASP.NET Core application that keeps its HTTP layer apart from its handlers, two ways:

- **As a mediator** (`Items/`): an endpoint calls `IMessageBus.InvokeAsync()`, and the handler runs right there,
  inside the HTTP request, with EF Core's transaction and Wolverine's outbox around it. Next to it is the same work
  written out by hand in an MVC controller, with no mediator, which is the contrast the tutorial draws, and the same
  work again as a Wolverine.Http endpoint, with no mediator *and* no hand-written plumbing.
- **As a command bus** (`Reservations/`): an endpoint calls `IMessageBus.PublishAsync()` and returns 202 straight
  away. The command waits on a durable local queue (stored in SQL Server, so it survives a crash), its handler runs
  in the background, and the notifications it sets off run on a queue of their own with their own retries.

The first half is the code behind Wolverine's [Wolverine as Mediator](https://wolverinefx.net/tutorials/mediator.html)
tutorial. The second half was the Wolverine repository's separate `CommandBus` sample, merged in here (see the end).

## Packages and versions

| Package | Version |
|---------|---------|
| WolverineFx.SqlServer | 7.0.0-rc.5 |
| WolverineFx.EntityFrameworkCore | 7.0.0-rc.5 |
| WolverineFx.Http | 7.0.0-rc.5 |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.5 |
| Microsoft.EntityFrameworkCore.SqlServer | 10.0.4 |
| Alba (tests) | 9.0.0 |
| xunit.v3 (tests) | 4.0.4 |

Everything targets `net10.0`, set once in [Directory.Build.props](Directory.Build.props).

## Running it

It needs SQL Server. From the root of this repository:

```bash
docker compose up -d sqlserver
cd InMemoryMediator/InMemoryMediator
dotnet run
```

The application creates the `in_memory_mediator` database, Wolverine's message tables and the `items` and
`reservations` tables when it starts, and listens on `http://localhost:5139`. Then:

```bash
# The mediator, three ways, and the Wolverine.Http way
curl -X POST http://localhost:5139/items/create  -H "Content-Type: application/json" -d '{"name":"Socks"}'
curl -X POST http://localhost:5139/items/create2 -H "Content-Type: application/json" -d '{"name":"Shoes"}'  # answers with the ItemCreated
curl -X POST http://localhost:5139/items/create3 -H "Content-Type: application/json" -d '{"name":"Hat"}'    # DoItAllMyselfItemController
curl -X POST http://localhost:5139/items         -H "Content-Type: application/json" -d '{"name":"Coat"}'   # Wolverine.Http, 201 Created
curl http://localhost:5139/items

# The command bus: both answer 202 Accepted at once
curl -X POST http://localhost:5139/reservations -H "Content-Type: application/json" \
  -d '{"reservationId":"0b5c2a35-3c55-4b55-9f1a-111111111111","restaurantName":"Chez Wolverine","time":"2026-12-24T18:30:00Z"}'
curl -X POST http://localhost:5139/reservations/confirm -H "Content-Type: application/json" \
  -d '{"reservationId":"0b5c2a35-3c55-4b55-9f1a-111111111111"}'
curl http://localhost:5139/reservations/0b5c2a35-3c55-4b55-9f1a-111111111111
```

The log shows `You created a new item with id ...` for every item but the one from `/items/create2`: there the
`ItemCreated` is the response to `InvokeAsync<ItemCreated>()`, so it isn't published. For a reservation it shows the
notification, the restaurant being told, and the audit handler.

## Testing it

From this folder, with SQL Server running:

```bash
dotnet test --solution InMemoryMediator.slnx
```

[ItemTests.cs](InMemoryMediator.Tests/ItemTests.cs) posts to each of the four item endpoints through Alba inside a
Wolverine tracked session, and checks the item was stored and the `ItemCreated` event handled (or, for
`/items/create2`, returned). `ItemHandler` is a pure function, so one test calls it with no database.
[ReservationTests.cs](InMemoryMediator.Tests/ReservationTests.cs) adds and confirms a reservation through the command
bus, and checks which local queue each handler ran on.

## Walkthrough

1. [Program.cs](InMemoryMediator/Program.cs): SQL Server message storage, EF Core transactions,
   `AutoApplyTransactions()`, durable local queues, the `ItemsDbContext`, and the Minimal API routes that call
   `InvokeAsync()` and `PublishAsync()`.
2. [Items/CreateItem.cs](InMemoryMediator/Items/CreateItem.cs): `ItemHandler` returns the `ItemCreated` event and a
   `Storage.Insert(item)`; Wolverine does the rest.
3. [Items/DoItAllMyselfItemController.cs](InMemoryMediator/Items/DoItAllMyselfItemController.cs): the same work by
   hand, with `IDbContextOutbox<T>`.
4. [Items/ItemEndpoints.cs](InMemoryMediator/Items/ItemEndpoints.cs): the Wolverine.Http version, plus `GET` by id
   with `[Entity]`.
5. [Reservations/ReservationCommands.cs](InMemoryMediator/Reservations/ReservationCommands.cs): the two commands and
   their handlers, `Storage.Insert` and `[Entity]` plus `Storage.Update`.
6. [Reservations/Notifications.cs](InMemoryMediator/Reservations/Notifications.cs): handlers pinned to the
   `notifications` queue with `[StickyHandler]` and retried with `[RetryNow]`, and a second handler for
   `ReservationConfirmed` on its own `audit` queue.

### What changed from the Wolverine samples

- `ItemHandler` is a pure function returning `Storage.Insert(item)`, with `AutoApplyTransactions()` instead of
  `[Transactional]` and an injected `ItemsDbContext`. `DoItAllMyselfItemController` is unchanged in spirit; it is the
  contrast.
- The `DatabaseSchemaCreator` hosted service is gone: `UseEntityFrameworkCoreWolverineManagedMigrations()` builds
  the EF Core tables, and the sample creates its own `in_memory_mediator` database (it used `master`).
- The `ItemsController` that listed items is a Wolverine.Http endpoint, and there is a Wolverine.Http version of
  "create an item".
- From `CommandBus`: Marten became EF Core on the same SQL Server database, so one application has one store; the
  handlers are pure functions with `[Entity]` and storage actions; the client chooses the reservation id; and the
  notification handlers use `[StickyHandler("notifications")]`. The old sample put `[LocalQueue("Notifications")]`
  on the handler classes, where Wolverine ignores it (it belongs on a message type), so they never ran on that queue.

## Where it came from

[`src/Samples/InMemoryMediator`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/InMemoryMediator) and
[`src/Samples/CommandBus`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/CommandBus) in
JasperFx/wolverine.
