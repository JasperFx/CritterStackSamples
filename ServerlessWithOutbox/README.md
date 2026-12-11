# ServerlessWithOutbox

A Wolverine.Http and Marten service in `DurabilityMode.ServerlessWithOutbox`, the mode for a function or a
container that scales to zero: no background agents, no listeners and no local queues, and still a
transactional outbox. It publishes to Google Cloud Pub/Sub, receives by HTTP push, and has its durability
pass triggered from outside. It goes with [Serverless](https://wolverinefx.net/guide/serverless) in the
Wolverine docs.

Everything runs locally against the Pub/Sub emulator, so the mechanics can be watched without a cloud
account. What it does not show is a real platform: IAM, cold starts, an instance frozen between requests.

## Packages and versions

| Package | Version | Why |
|---|---|---|
| `WolverineFx.Http.Marten` | 7.0.0-rc.10 | Wolverine.Http, Wolverine.Marten, Wolverine and Marten 10.0.0 |
| `WolverineFx.Pubsub` | 7.0.0-rc.10 | The Pub/Sub transport |
| `WolverineFx.Pubsub.Http` | 7.0.0-rc.10 | `MapPubsubPushReceiver` |
| `WolverineFx.RuntimeCompilation` | 7.0.0-rc.10 | Roslyn, for development |
| Alba, xunit.v3 | 9.0.0, 4.0.4 | The tests |

`net10.0`.

## Running it

PostgreSQL and the Pub/Sub emulator, from the repository root:

```bash
docker compose up -d
docker compose --profile gcp-pubsub up -d
```

Then, from this folder:

```bash
./setup-emulator.sh                     # the "orders" topic and its PUSH subscription
cd ServerlessWithOutbox && dotnet run   # http://localhost:5319
```

```bash
curl -i -X POST http://localhost:5319/orders -H 'content-type: application/json' -d '{"sku":"widget","quantity":2}'
curl http://localhost:5319/orders/<id>                        # confirmed: true, audited: false
curl -X POST http://localhost:5319/_wolverine/durability/pass
curl http://localhost:5319/orders/<id>                        # audited: true
```

What happens:

1. `POST /orders` stores the order and an `OrderPlaced` outbox row in one transaction, then sends
   `OrderPlaced` to the `orders` topic before the 201 goes back.
2. The emulator pushes it to `POST /pubsub/push`. The handler runs inside that request and confirms the
   order. Its 200 is the acknowledgement.
3. That handler also returns `AuditOrder`, a message this application handles itself. There are no local
   queues, so it goes to the durable inbox and waits.
4. `POST /_wolverine/durability/pass` is what a scheduler would call every minute. It handles `AuditOrder`.

The emulator runs in a container and pushes to `host.docker.internal:5319`, which Docker Desktop provides.
On Linux, set `PUSH_HOST` for `setup-emulator.sh` to the host's address on the Docker bridge.

## Testing it

```bash
dotnet test --solution ServerlessWithOutbox.slnx    # PostgreSQL only: Pub/Sub is stubbed
./serverless-smoke.sh                               # the four steps above, against the emulator
./serverless-smoke.sh --outage                      # and a Pub/Sub outage, about a minute longer
```

The Alba tests cover the endpoint, the published message, and that `AuditOrder` runs at
`RunDurabilityPassAsync` and not before. The smoke script covers what only a broker can show: the push
delivery, and with `--outage` the outbox itself. It stops the emulator, places an order (201, in about six
seconds, with the send failing), restarts the emulator, shows that a pass straight away sends nothing, and
waits for a later pass to send the stranded message.

## Walkthrough

1. **`Program.cs`**. `Durability.Mode = DurabilityMode.ServerlessWithOutbox`. No `AutoProvision()`.
   `ListenToPubsubTopic("orders")` declares an endpoint that is never polled: it tells the push receiver
   how to read that subscription. The two routes at the bottom each make an authorization decision,
   because mapping them throws otherwise.
2. **`Orders/PlaceOrder.cs`**. An ordinary endpoint. Nothing in it knows the mode.
3. **`Orders/OrderPlacedHandler.cs`**. The pushed message's handler, and the message it cascades to this
   same application.
4. **`setup-emulator.sh`**. The push subscription, created outside Wolverine.
5. **`serverless-smoke.sh`**. Read the `--outage` half for what the outbox guarantees.

## What it taught us

- **A stranded message waits for `OutboxStaleTime`**, 60 seconds in this mode, before a pass will send it.
  A pass a few seconds after the failure reports nothing to do. That is deliberate: the instance that
  stored the row may still be sending it.
- **A request made while the broker is down still answers 201**, after the send times out (about six
  seconds here). The log says `Unable to send outgoing message ... inline ... It is left in the outbox to
  be recovered by a later durability pass`.
- **`storage flush` starts the whole host, Kestrel included.** Beside a running instance on the same machine
  it fails with "address already in use" unless it gets its own `ASPNETCORE_URLS`. As a job in its own
  container that never comes up.
- **`dotnet run --no-launch-profile` is Production**, where Wolverine 7 expects pre-generated code and
  stops with `MissingPreBuiltTypesException`. A deployed image runs `codegen write` at build time.
- **A `Validate` method applies to every endpoint in its class.** The `GET` is in its own class because
  `Validate(PlaceOrder)` beside it made the read fail with `UnResolvableVariableException`.
- **The startup warning about requeues is real**: `ListenToPubsubTopic` in this mode is durable, and a
  requeue publishes a copy to the topic, which every subscription on it receives.
