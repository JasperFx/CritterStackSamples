# Middleware (AppWithMiddleware)

Custom Wolverine middleware: an `AccountLookupMiddleware` that loads the `Account` an `IAccountCommand` refers to,
stops the handling (and answers the sender with `InvalidAccount`) when there isn't one, and otherwise pushes the
`Account` into the handler. It is applied by message type, to every handler whose message implements
`IAccountCommand`. Marten stores the accounts; FluentValidation checks the commands. This is the code behind
Wolverine's [Custom Middleware](https://wolverinefx.net/tutorials/middleware.html) tutorial, and snippets on the
[Middleware](https://wolverinefx.net/guide/handlers/middleware.html),
[Test Automation Support](https://wolverinefx.net/guide/testing.html),
[Durable Messaging](https://wolverinefx.net/guide/durability/),
[Message Expiration](https://wolverinefx.net/guide/messaging/expiration.html) and
[Extensions](https://wolverinefx.net/guide/extensions.html) pages. It was first shown in
[Introducing Wolverine for Effective Server Side .NET Development](https://jeremydmiller.com/2022/12/12/introducing-wolverine-for-effective-server-side-net-development/).

## Packages and versions

| Package | Version |
|---------|---------|
| WolverineFx.Http.Marten (brings WolverineFx, WolverineFx.Http, WolverineFx.Marten and Marten) | 7.0.0-rc.5 |
| WolverineFx.FluentValidation | 7.0.0-rc.5 |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.5 |
| Alba (tests) | 9.0.0 |
| NSubstitute (tests) | 5.3.0 |
| xunit.v3 (tests) | 4.0.4 |

Everything targets `net10.0`, set once in [Directory.Build.props](Directory.Build.props).

## Running it

It needs PostgreSQL. From the root of this repository:

```bash
docker compose up -d
cd Middleware/AppWithMiddleware
dotnet run
```

The application creates the `app_with_middleware` database and its `accounts` schema when it starts, and listens on
`http://localhost:5240`. Then:

```bash
# Open an account. 201 Created, with its url in the Location header
curl -i -X POST http://localhost:5240/accounts -H "Content-Type: application/json" \
  -d '{"balance":1000,"minimumThreshold":100}'

# Debit and credit it (202 Accepted: the body goes to Wolverine as a message)
curl -X POST http://localhost:5240/accounts/debit -H "Content-Type: application/json" \
  -d '{"accountId":"<the id>","amount":950}'
curl -X POST http://localhost:5240/accounts/credit -H "Content-Type: application/json" \
  -d '{"accountId":"<the id>","amount":25}'

curl http://localhost:5240/accounts/<the id>
```

Debit an account below its minimum threshold and the log says it's low; below zero and it says it's overdrawn (and
schedules a deadline ten days out). Debit an account that doesn't exist and the middleware logs
`Unable to find an account for ..., aborting the requested operation`.

`dotnet run -- codegen preview` shows the code Wolverine generates around each handler, with the middleware's
`LoadAsync()` call and the `if (continuation == HandlerContinuation.Stop) return;` it adds.

## Testing it

From this folder:

```bash
dotnet test --solution Middleware.slnx
```

[AccountMiddlewareTests.cs](AppWithMiddleware.Tests/AccountMiddlewareTests.cs) runs the application through Alba
and Wolverine tracked sessions: the middleware handing the account to the credit and debit handlers, stopping a
debit for an account that doesn't exist, the overdrawn path (the `AccountOverdrawn` message and the scheduled
deadline), the `AccountUpdated` message going out with a "deliver within" rule, FluentValidation refusing a debit of
nothing, and the HTTP endpoints. [when_the_account_is_overdrawn.cs](AppWithMiddleware.Tests/when_the_account_is_overdrawn.cs)
unit tests `DebitAccountHandler` with Wolverine's `TestMessageContext` and an NSubstitute `IDocumentSession`.
[AppFixture.cs](AppWithMiddleware.Tests/AppFixture.cs) shares one Alba host, with external transports disabled
(the application has none, but that's the snippet the Extensions and Testing pages show).

## Walkthrough

1. [Accounts/Account.cs](AppWithMiddleware/Accounts/Account.cs), top to bottom: the `Account` document; the
   repetitive "load it, log and return if it's missing" code the tutorial starts from (`Samples.Handle`, not a
   real handler); the `IAccountCommand` interface; `CreditAccount` and its handler, which takes the `Account` as an
   argument and returns `Storage.Update(account)`; the `AccountLookupMiddleware`; `DebitAccount`, its validator and
   its handler, which shows the other style (taking `IMessageContext` and sending messages with it); and
   `AccountUpdated` with `[DeliverWithin(5)]`.
2. [Program.cs](AppWithMiddleware/Program.cs): `Policies.ForMessagesOfType<IAccountCommand>().AddMiddleware(...)`,
   `UseFluentValidation()`, `AutoApplyTransactions()` and the "signalr" local queue for `AccountUpdated`.
3. [Accounts/AccountAlerts.cs](AppWithMiddleware/Accounts/AccountAlerts.cs): the handlers for the messages a debit
   sends. The ones that are `IAccountCommand`s get the middleware too.
4. [Accounts/AccountEndpoints.cs](AppWithMiddleware/Accounts/AccountEndpoints.cs): open an account (`Storage.Insert`)
   and read one (`[Entity]`).

### What changed from the Wolverine sample

- `AutoApplyTransactions()` replaces `[Transactional]`, and `CreditAccountHandler` returns `Storage.Update(account)`
  instead of taking `IDocumentSession`. `DebitAccountHandler` keeps `IDocumentSession` and `IMessageContext`, because
  the Testing and Durable Messaging pages use it to show exactly that style.
- The comment in `AccountLookupMiddleware` now names `Load`/`LoadAsync` too, the convention the method actually uses.
- The handlers for `LowBalanceDetected`, `AccountOverdrawn`, `EnforceAccountOverdrawnDeadline` and `AccountUpdated`
  are new: the old sample sent those messages with nowhere to handle them. `EnforceAccountOverdrawnDeadline` is a
  plain scheduled message now; it was a saga `TimeoutMessage`, with no saga.
- Wolverine.Http endpoints replace the empty `AddControllers()` and the Minimal API route. The RabbitMQ reference,
  which nothing used, is gone. Its own database (`app_with_middleware`), created at startup.
- [AppFixture.cs](AppWithMiddleware.Tests/AppFixture.cs) sets `JasperFxOptions.RememberedApplicationAssembly` as a
  workaround for [wolverine#6193](https://github.com/JasperFx/wolverine/issues/6193): under `WebApplicationFactory`,
  `UseFluentValidation()` makes Wolverine adopt the test project as the application assembly. `dotnet run` is not
  affected.

## Where it came from

[`src/Samples/Middleware`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/Middleware) in
JasperFx/wolverine.
