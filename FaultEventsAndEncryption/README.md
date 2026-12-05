# Fault events and message encryption

Two Wolverine features for when things go wrong, or must not leak:

- **Fault events.** With `PublishFaultEvents()`, a message that ends up in the dead letter queue publishes a
  `Fault<T>` carrying the original message, the exception and the number of attempts, for any handler that wants to
  know. One message type opts out with `DoNotPublishFault()`.
- **Encryption.** `PaymentDetails` is encrypted with AES-256-GCM on its way out (`Encrypt()` per message type) and
  sent over Wolverine's TCP transport, so the encrypted bytes really cross a wire. The receiving listener has
  `RequireEncryption()`, so a payment that arrives unencrypted goes to the dead letter queue before anything reads
  it. `Encrypt()` covers `Fault<PaymentDetails>` too.

It goes with Wolverine's [error handling](https://wolverinefx.net/guide/handlers/error-handling.html) page (fault
events) and [Message Encryption](https://wolverinefx.net/guide/runtime/encryption.html). It merges two
configuration-only demos from the Wolverine repository, `FaultEventsDemo` and `EncryptionDemo` (see the end).

## Packages and versions

| Package | Version |
|---------|---------|
| WolverineFx.Http | 7.0.0-rc.5 |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.5 |
| Alba (tests) | 9.0.0 |
| xunit.v3 (tests) | 4.0.4 |

Everything targets `net10.0`, set once in [Directory.Build.props](Directory.Build.props).

## Running it

No Docker needed.

```bash
cd FaultEventsAndEncryption/FaultEventsAndEncryption
dotnet run
```

It listens for HTTP on `http://localhost:5250` and for payments on TCP port 5590. Each `POST` hands its body to
Wolverine as a message and answers 202:

```bash
curl -X POST http://localhost:5250/orders   -H "Content-Type: application/json" -d '{"id":"0b5c2a35-3c55-4b55-9f1a-222222222222","sku":"SKU-1"}'
curl -X POST http://localhost:5250/payments -H "Content-Type: application/json" -d '{"cardNumber":"4111-1111-1111-1111","amount":99.99}'
curl -X POST http://localhost:5250/payments -H "Content-Type: application/json" -d '{"cardNumber":"4111-1111-1111-1111","amount":20000}'
curl -X POST http://localhost:5250/chatter  -H "Content-Type: application/json" -d '{"tick":42}'

# The faults the fault handlers have seen so far
curl http://localhost:5250/faults
```

The order always fails and its fault is logged and listed; the small payment is received; the big one is declined
and its (encrypted) fault is listed; the chatter fails without a fault.

The encryption key is `Encryption:Key` in `appsettings.json`: 32 random bytes, for the demo only. A real application
reads its keys from a key vault through its own `IKeyProvider`, wrapped in `CachingKeyProvider`.

## Testing it

From this folder:

```bash
dotnet test --solution FaultEventsAndEncryption.slnx
```

[FaultEventTests.cs](FaultEventsAndEncryption.Tests/FaultEventTests.cs) uses tracked sessions and their
`AutoFaultsPublished` and `MovedToErrorQueue` collections: a failed order publishes a `Fault<OrderPlaced>` that its
subscriber handles, chatter fails without one, a declined payment publishes a `Fault<PaymentDetails>`, and the
faults can be read over HTTP. [EncryptionTests.cs](FaultEventsAndEncryption.Tests/EncryptionTests.cs) checks that a
payment leaves for `tcp://localhost:5590` as `application/wolverine-encrypted+json` and is handled, that an order is
plain JSON, and that a second host sending a payment **without** encryption to port 5590 gets it dead lettered with
`EncryptionPolicyViolationException`.

## Walkthrough

1. [Program.cs](FaultEventsAndEncryption/Program.cs): all of the configuration, fault events first, then encryption.
2. [Orders.cs](FaultEventsAndEncryption/Orders.cs): the always failing `OrderPlaced` handler, the
   `Fault<OrderPlaced>` subscriber (which tells an automatic fault from a hand-published one by its header), and
   `HighVolumeChatter`.
3. [Payments.cs](FaultEventsAndEncryption/Payments.cs): `PaymentDetails`, its handler, and the
   `Fault<PaymentDetails>` subscriber.
4. [FaultLog.cs](FaultEventsAndEncryption/FaultLog.cs): remembers faults for `GET /faults`.

### What changed from the Wolverine samples

- The two demos were console programs that published three messages and waited two seconds. Both said themselves
  that their local queues never serialized anything, so encryption was configured but never happened. Here the
  payments go over TCP, and the tests prove both sides of it.
- They configured the same `PaymentDetails` encryption twice; now once.
- An HTTP surface replaces the hard-coded messages, so you can try it with curl.

## Where it came from

[`src/Samples/FaultEventsDemo`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/FaultEventsDemo) and
[`src/Samples/EncryptionDemo`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/EncryptionDemo) in
JasperFx/wolverine.
