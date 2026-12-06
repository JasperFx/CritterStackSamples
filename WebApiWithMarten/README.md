# WebApiWithMarten

Marten as Wolverine's transactional outbox and inbox, shown every way the docs show it: a message handler with
Wolverine's transactional middleware, the same handler written longhand with `IMartenOutbox`, an MVC controller and
Minimal API endpoints using the outbox directly, a Minimal API endpoint handing off to a Wolverine handler, and a
Wolverine.Http endpoint. Every one of them stores an `Order` and publishes `OrderCreated` to a local queue with a
durable inbox. It's the sample behind [Marten integration](https://wolverinefx.io/guide/durability/marten/),
[Marten as transactional outbox](https://wolverinefx.io/guide/durability/marten/outbox.html),
[Marten as inbox](https://wolverinefx.io/guide/durability/marten/inbox.html) and
[transactional middleware](https://wolverinefx.io/guide/durability/marten/transactional-middleware.html).

The controller and the Minimal API endpoints are here on purpose: the docs use them to show that the outbox works
from any ASP.NET Core code. For new code, the Wolverine.Http endpoint in
[Orders/OrderEndpoints.cs](WebApiWithMarten/Orders/OrderEndpoints.cs) is the one to copy.

## Packages

| Package | Version |
|---------|---------|
| WolverineFx.Http.Marten (brings WolverineFx.Http, WolverineFx.Marten and Marten) | 7.0.0-rc.6 |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.6 |
| Marten (through Wolverine) | 10.0.0-rc.5 |
| Alba (tests) | 9.0.0 |
| xunit.v3 (tests) | 4.0.4 |

## Running it

From the repository root, start PostgreSQL:

```bash
docker compose up -d
```

Then:

```bash
cd WebApiWithMarten/WebApiWithMarten
dotnet run
```

The application creates its own `web_api_with_marten` database on startup. It listens on http://localhost:5215:

```bash
curl -i -X POST http://localhost:5215/orders -H "Content-Type: application/json" -d '{"description":"Five hats"}'
curl -X POST http://localhost:5215/orders/controller -H "Content-Type: application/json" -d '{"description":"A coat"}'
curl -X POST http://localhost:5215/orders/minimal -H "Content-Type: application/json" -d '{"description":"Gloves"}'
curl -X POST http://localhost:5215/orders/create -H "Content-Type: application/json" -d '{"description":"A scarf"}'
curl http://localhost:5215/orders
```

Each one logs `I got an OrderCreated ...` once the order is committed.

## Testing it

```bash
cd WebApiWithMarten
dotnet test --solution WebApiWithMarten.slnx
```

One Alba theory posts to each of the four HTTP routes inside a tracked session and checks that the order was stored
and that `OrderCreated` was handled from `local://important`. Three more invoke the `CreateOrder`,
`CreateUrgentOrder` and `CreateOrderLonghand` handlers directly. Each test starts from an empty database.

## Walkthrough

1. [Program.cs](WebApiWithMarten/Program.cs): Marten with `IntegrateWithWolverine()`, the `important` local queue
   with a durable inbox and `OrderCreated` routed to it, and the two Minimal API endpoints.
2. [Orders/OrderHandlers.cs](WebApiWithMarten/Orders/OrderHandlers.cs): the shorthand handler (`[Transactional]`, a
   cascaded `OrderCreated` and `Storage.Insert()`), the alternative that sets delivery options on the cascaded
   message, and the longhand handler that drives `IMartenOutbox` and `SaveChangesAsync()` itself.
3. [Orders/CreateOrderController.cs](WebApiWithMarten/Orders/CreateOrderController.cs): the outbox from an MVC
   controller.
4. [Orders/OrderEndpoints.cs](WebApiWithMarten/Orders/OrderEndpoints.cs): the same thing as a Wolverine.Http endpoint,
   plus reading the orders back.

## What changed from the Wolverine sample

- The three handlers all handled `CreateOrder`, so Wolverine ran all three for every message. Each now has its own
  command: `CreateOrder` (shorthand), `CreateUrgentOrder` (the alternative) and `CreateOrderLonghand`.
- `sample_shorthand_order_handler` and `sample_shorthand_order_handler_alternative` no longer take `IDocumentSession`
  or `IMessageBus`: they return `Storage.Insert(order)` and the cascaded `OrderCreated`, the alternative wrapping it
  with `WithDeliveryOptions(new DeliveryOptions { DeliverWithin = 5.Minutes() })` instead of calling `bus.SendAsync()`.
- The controller was never mapped (no `AddControllers()`/`MapControllers()`) and shared the `/orders/create2` route
  with a Minimal API endpoint. The routes are now `/orders/controller`, `/orders/minimal` and `/orders/create`.
- `OrderCreated` is routed to the `important` queue, so the durable inbox in `sample_integrating_wolverine_with_marten`
  is actually used.
- The `.IntegrateWithWolverine("wolverine_messages")` comment is now the Wolverine 7 form,
  `.IntegrateWithWolverine(x => x.MessageStorageSchemaName = "wolverine_messages")`, and
  `builder.Host.ApplyJasperFxExtensions()` is gone; the sample doesn't need it.
- New: the Wolverine.Http endpoints, and tests.

`AutoApplyTransactions()` is deliberately off in this sample (the sample standard turns it on everywhere else),
because the transactional middleware page is about opting in with `[Transactional]`, and the longhand handler commits
its own session.

Every docs region is still here: `sample_integrating_wolverine_with_marten`,
`sample_delegate_to_command_bus_from_minimal_api`, `sample_create_order_through_minimal_api` (Program.cs),
`sample_createordercontroller`, `sample_shorthand_order_handler`, `sample_shorthand_order_handler_alternative` and
`sample_longhand_order_handler`.

## Where it came from

[`src/Samples/WebApiWithMarten`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/WebApiWithMarten) in
JasperFx/wolverine.
