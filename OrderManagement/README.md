# Order Management

Two services that talk over RabbitMQ: a **RetailClient** that places orders, and an **Orders** service that records
them and decides whether each customer has the credit for it. It shows request/reply between services
(`InvokeAsync<T>()` across a broker), integration events on fanout exchanges, a saga that starts from one of those
events, an event-sourced order, and a shared project of message contracts. It goes with Wolverine's
[RabbitMQ](https://wolverinefx.net/guide/messaging/transports/rabbitmq/) and
[Sagas](https://wolverinefx.net/guide/durability/sagas.html) guides.

```
RetailClient                         RabbitMQ                                   Orders
------------                         --------                                   ------
POST /orders ── PlaceOrder ──────▶ order-management.orders ──────────────▶ PlaceOrderHandler
             ◀── OrderAccepted (reply) ◀─────────────────────────────────── starts the PurchaseOrder stream
                                                                             publishes OrderPlaced
                                    order-management.orders-placed (fanout)
                                      └▶ order-management.order-saga ─────▶ Order saga: ReserveCredit
                                                                               ReserveCreditHandler (local)
                                                                             CreditReserved / CreditLimitExceeded
                                                                             ApproveOrder / RejectOrder (local)
                                                                             appends and publishes the outcome
                                    order-management.order-outcomes (fanout)
OrderOutcomeHandler ◀──────────────── └ order-management.retail-client ◀─── OrderApproved / OrderRejected
```

## Packages and versions

| Package | Version | Used by |
|---------|---------|---------|
| WolverineFx.Http.Marten (brings WolverineFx, WolverineFx.Http, WolverineFx.Marten and Marten) | 7.0.0-rc.5 | Orders |
| WolverineFx.Http | 7.0.0-rc.5 | RetailClient |
| WolverineFx.RabbitMQ | 7.0.0-rc.5 | both |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.5 | both |
| Alba (tests) | 9.0.0 | |
| xunit.v3 (tests) | 4.0.4 | |

Everything targets `net10.0`, set once in [Directory.Build.props](Directory.Build.props).

## Running it

It needs PostgreSQL and RabbitMQ. From the root of this repository:

```bash
docker compose up -d postgresql rabbitmq
```

Then the two services, in two terminals (Orders first, since it declares the exchanges):

```bash
cd OrderManagement/Orders && dotnet run          # http://localhost:5260
cd OrderManagement/RetailClient && dotnet run    # http://localhost:5261
```

Orders creates the `order_management` database on startup, and four customers with credit limits from 1,000 (Bob) to
25,000 (Jane):

```bash
curl http://localhost:5260/customers

# Place an order through the retail client. The answer is the Orders service's reply
curl -X POST http://localhost:5261/orders -H "Content-Type: application/json" \
  -d '{"customerId":"alice@tempuri.org","amount":1200}'
# {"orderId":"..."}

curl http://localhost:5261/orders/{orderId}      # the retail client's view: Approved
curl http://localhost:5260/orders/{orderId}      # the Orders service's PurchaseOrder

# Bob can't afford this one
curl -X POST http://localhost:5261/orders -H "Content-Type: application/json" \
  -d '{"customerId":"bob@tempuri.org","amount":1200}'
```

The RetailClient logs `Order ... was approved` or `Order ... was rejected: Only 1000 of 1000 credit left`. The RabbitMQ
management UI at http://localhost:15672 (guest/guest) shows the queues and exchanges.

## Testing it

From this folder, whose `global.json` puts `dotnet test` on Microsoft.Testing.Platform:

```bash
dotnet test --solution OrderManagement.slnx
```

The tests need the same PostgreSQL and RabbitMQ. [AppFixture.cs](OrderManagement.Tests/AppFixture.cs) starts both
services in the test process through Alba, talking through the real broker, and purges their queues first.
[PlacingOrdersTests.cs](OrderManagement.Tests/PlacingOrdersTests.cs) posts an order to the RetailClient inside a
tracked session that also tracks the Orders host and includes external transports, so it waits until the RetailClient
has received `OrderApproved` or `OrderRejected` before asserting on both services: approval within the limit,
rejection over it, credit used up order by order, and an unknown customer.
[PureFunctionTests.cs](OrderManagement.Tests/PureFunctionTests.cs) calls the saga and the credit check directly.

## Walkthrough

1. [Messages/Contracts.cs](Messages/Contracts.cs): the only types the services share. Everything else stays inside
   the service that owns it.
2. [RetailClient/Shopping/Shopping.cs](RetailClient/Shopping/Shopping.cs): `POST /orders` sends `PlaceOrder` and waits
   for the `OrderAccepted` reply with `IMessageBus.InvokeAsync<T>()`, the one place the sample injects the bus, and the
   handlers for the outcome events. [RetailClient/Program.cs](RetailClient/Program.cs) routes `PlaceOrder` to the
   Orders queue and binds its own queue to the outcomes exchange.
3. [Orders/PurchaseOrders/PurchaseOrder.cs](Orders/PurchaseOrders/PurchaseOrder.cs): `PlaceOrderHandler` returns the
   reply, the new event stream and the `OrderPlaced` integration event, all committed together. `ApproveOrderHandler`
   and `RejectOrderHandler` use `[WriteAggregate]` and return `(Events, OutgoingMessages)`: the event goes on the
   order's stream and out to the other services.
4. [Orders/PurchaseOrders/OrderSaga.cs](Orders/PurchaseOrders/OrderSaga.cs): the `Order` saga, started by
   `OrderPlaced` from the exchange, asks for credit and turns the answer into a decision.
5. [Orders/Credit/CustomerCredit.cs](Orders/Credit/CustomerCredit.cs): the credit check, loading the customer with
   `[Entity]` and saving it with `Storage.Update()`, under optimistic concurrency.
6. [Orders/Program.cs](Orders/Program.cs): Marten as the store and the inbox and outbox, durable listeners and senders,
   a retry for the concurrency check, and the RabbitMQ topology.

## Where it came from

Moved from [`src/Samples/OrderManagement`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/OrderManagement)
in JasperFx/wolverine, where it was unfinished: the saga sent `ReserveCredit` and `ApproveOrder` but nothing handled
them, and `CreditReserved` and `CreditLimitExceeded` were never sent, so no order ever got past "Placed". The rewrite
keeps its shape (a retail client, an orders service, shared contracts, request/reply over RabbitMQ, an event-sourced
order, `OrderPlaced` on a fanout exchange starting a saga) and finishes it:

- The credit check exists, in the Orders service, with customer credit seeded where the original seeded customers.
- The saga and the order handlers are pure functions: no injected `IDocumentSession`, no `SaveChangesAsync()`.
- The reply to `PlaceOrder` is its own `OrderAccepted` contract, instead of the Orders service's projection type,
  so the retail client no longer references the Orders project.
- The console prompt (`Create new order?`) became an HTTP endpoint, and both services are Wolverine.HTTP applications.
- Commands internal to the Orders service (`ReserveCredit`, `ApproveOrder`, `RejectOrder` and the credit replies)
  moved out of the shared contracts.
- Tests.
