# EFCoreSample

Wolverine with Entity Framework Core and SQL Server: the EF Core transactional middleware around message handlers and
HTTP endpoints, the transactional outbox through a `DbContext` (inside Wolverine, and from an MVC controller with
`IDbContextOutbox`), an EF Core saga, and seed data for tests. It goes with the Wolverine docs pages under
[Entity Framework Core](https://wolverinefx.net/guide/durability/efcore/): transactional middleware, outbox and
inbox, and sagas, and with [SQL Server](https://wolverinefx.net/guide/durability/sqlserver.html) and
[Managing Message Storage](https://wolverinefx.net/guide/durability/managing.html).

## Packages

| Package | Version |
|---------|---------|
| WolverineFx.Http, WolverineFx.EntityFrameworkCore, WolverineFx.SqlServer, WolverineFx.RuntimeCompilation | 7.0.0-rc.5 |
| Microsoft.EntityFrameworkCore.SqlServer | 10.0.4 |
| Alba (tests) | 9.0.0 |
| xunit.v3 (tests) | 4.0.4 |

Versions live in [Directory.Build.props](Directory.Build.props).

## Running it

SQL Server from the repository's [docker-compose.yml](../docker-compose.yml) (port 1434, `sa` / `P@55w0rd`):

```bash
docker compose up -d sqlserver
dotnet run --project ItemService
```

On startup the service creates the `efcore_sample` database, then Wolverine builds its own tables (schema
`wolverine`) and the tables of every registered `DbContext` (schema `sample`). It listens on
`http://localhost:5299`:

```bash
# A Wolverine.HTTP endpoint: 201 with the new id; watch the log for "You created a new item"
curl -s -X POST http://localhost:5299/items -H 'content-type: application/json' -d '{"name":"Widget"}'
curl -s http://localhost:5299/items/<id>

# The same, through the MVC controller and IDbContextOutbox
curl -s -X POST http://localhost:5299/items/create2 -H 'content-type: application/json' -d '{"name":"Gadget"}'

# Start the Order saga: under 1000 is approved, over it is rejected. Watch the log
curl -s -X POST http://localhost:5299/orders -H 'content-type: application/json' \
  -d '{"orderId":"order-1","customerId":"customer-1","amount":250}'
```

## Testing it

```bash
dotnet test --solution EFCoreSample.slnx
```

Against the same SQL Server. Each test runs inside a Wolverine tracked session, so it waits for the cascaded
`ItemCreated` (or every step of the saga) before it looks in the database:

- `creating_items`: an item created through the message handler, through the handler that uses a `DbContext`
  registered without Wolverine's integration, through the Wolverine.HTTP endpoint (and read back with `[Entity]`,
  404 when missing), and through both controller actions that use the `DbContext` outbox. One test resets the
  data with `ResetAllDataAsync<ItemsDbContext>()` and checks the seed data came back.
- `order_saga`: an order within the credit limit is approved and one over it is rejected, and in both cases EF Core
  deletes the completed saga. One more calls the saga's methods directly, with no host.

## Walkthrough

1. [Program.cs](ItemService/Program.cs): the `DbContext` registrations, SQL Server message storage,
   `UseEntityFrameworkCoreTransactions()`, `AutoApplyTransactions()`, durable local queues, and building the schema
   on startup.
2. [Items/CreateItemCommandHandler.cs](ItemService/Items/CreateItemCommandHandler.cs): a message handler that takes
   an `ItemsDbContext`. Wolverine calls `SaveChangesAsync()` and commits the cascaded `ItemCreated` in the same
   transaction.
3. [Items/ItemEndpoints.cs](ItemService/Items/ItemEndpoints.cs): how you'd write it today, a pure function returning
   `Storage.Insert(item)` and the cascaded message, plus a GET with `[Entity]`.
4. [Items/CreateItemController.cs](ItemService/Items/CreateItemController.cs): the outbox from outside Wolverine,
   with `IDbContextOutbox<T>` and with `IDbContextOutbox.Enroll()`.
5. [Items/ItemsDbContext.cs](ItemService/Items/ItemsDbContext.cs) and
   [Items/SeedSampleItems.cs](ItemService/Items/SeedSampleItems.cs): the `DbContext` types and the seed data.
6. [Orders/Order.cs](ItemService/Orders/Order.cs): the `Order` saga and the `OrdersDbContext` that maps it. That
   mapping is all it takes for Wolverine to store the saga with EF Core.
   [Orders/OrderSteps.cs](ItemService/Orders/OrderSteps.cs) starts it over HTTP and stands in for the credit service.

## Where it came from

[`src/Samples/EFCoreSample`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/EFCoreSample) in
JasperFx/wolverine. Every documentation region is still here under its old name, most in the same file names, now
under `Items/` and `Orders/`. What changed on the way:

- `sample_handler_using_efcore` lost its `[Transactional]` attribute: `AutoApplyTransactions()` (now in
  `sample_registering_efcore_middleware`) applies the middleware to every handler that uses a `DbContext`.
- `sample_registering_efcore_middleware` also turns on `UseEntityFrameworkCoreWolverineManagedMigrations()`, which
  builds the `DbContext` tables. That replaces the old `DatabaseSchemaCreator` hosted service.
- `sample_resource_setup_on_startup` is `builder.Services.AddResourceSetupOnStartup()`, the same hosted service as
  the old `builder.Host.UseResourceSetupOnStartup()`.
- The `Order` saga was in the old sample without the `OrdersDbContext` registered or anything to handle the messages
  it sends; both are here now, and the saga marks itself completed once approved too.
- The Minimal API routes that called `IMessageBus.InvokeAsync()` and the `[Transactional]` HTTP endpoint became the
  one pure `POST /items` endpoint. Commands and events are records.
- Wolverine's resource setup builds tables but not the SQL Server database, so `Program.cs` creates `efcore_sample`
  with Weasel's `SqlServerMigrator.EnsureDatabaseExistsAsync()` before anything connects. That means a command such
  as `dotnet run -- codegen write` needs SQL Server running too.
