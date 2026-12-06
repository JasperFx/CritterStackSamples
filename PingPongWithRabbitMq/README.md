# Ping/Pong over RabbitMQ

The [PingPong](../PingPong/) pair again, this time through RabbitMQ: the *Pinger* sends a `PingMessage` to the
`ping-pong-pings` exchange every second, the *Ponger* listens to the queue bound to it and answers each one with a
`PongMessage` sent back to the Pinger's `ping-pong-pongs` queue. Wolverine declares the exchange, the queues and the
binding itself (`AutoProvision()`). This is the code on Wolverine's
[RabbitMQ transport](https://wolverinefx.net/guide/messaging/transports/rabbitmq/) page.

Unlike PingPong, the two applications **don't share a messages assembly**. Each has its own copy of the two message
types, and `[MessageIdentity("Ping")]` / `[MessageIdentity("Pong")]` give them the same name on the wire, which is
how Wolverine matches them up.

## Packages and versions

| Package | Version |
|---------|---------|
| WolverineFx.RabbitMQ | 7.0.0-rc.6 |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.6 |
| xunit.v3 (tests) | 4.0.4 |

Everything targets `net10.0`, set once in [Directory.Build.props](Directory.Build.props).

## Running it

It needs RabbitMQ. From the root of this repository:

```bash
docker compose up -d rabbitmq
```

Then, in two terminals, the Ponger first (it declares the `ping-pong-pings` exchange and queue):

```bash
cd PingPongWithRabbitMq/Ponger
dotnet run
```

```bash
cd PingPongWithRabbitMq/Pinger
dotnet run
```

The Pinger logs `Sending ping #1` and `Got pong #1`, the Ponger `Got ping #1`. Both read the broker from
`ConnectionStrings:rabbitmq` (`amqp://guest:guest@localhost:5672`) through `UseRabbitMqUsingNamedConnection()`, the
name an Aspire AppHost would give it. The RabbitMQ management UI at http://localhost:15672 (guest/guest) shows the
exchange, the queues and the binding.

## Testing it

From this folder, with RabbitMQ running:

```bash
dotnet test --solution PingPongWithRabbitMq.slnx
```

[PingPongTests.cs](PingPongWithRabbitMq.Tests/PingPongTests.cs) starts both applications in the test process from
their own `Program` and follows one tracked session across both hosts and the broker: the Pinger's pings come back as
pongs, and the Pinger's `PingMessage(1000)` arrives at the Ponger as the Ponger's own `PingMessage` type and is
answered with `PongMessage(1000)`. [ApplicationHost.cs](PingPongWithRabbitMq.Tests/ApplicationHost.cs) is the same
helper as in PingPong.

## Walkthrough

1. [Pinger/Messages.cs](Pinger/Messages.cs) and [Ponger/Messages.cs](Ponger/Messages.cs): two copies of the messages,
   tied together by `[MessageIdentity]`.
2. [Pinger/Program.cs](Pinger/Program.cs): listen to `ping-pong-pongs`, publish `PingMessage` to the
   `ping-pong-pings` exchange, connect by connection string name and provision what's declared.
   `AddResourceSetupOnStartup()` sets the broker objects up as the application starts.
3. [Pinger/PingerService.cs](Pinger/PingerService.cs): sends a ping every second.
4. [Ponger/Program.cs](Ponger/Program.cs): listen to `ping-pong-pings` with a 15 second time to live, declare the
   exchange and its binding, and purge the queues on startup.
5. [Ponger/PingHandler.cs](Ponger/PingHandler.cs): answers with `Respond.ToSender(...)`; the reply address travels in
   the message headers.

### What changed from the Wolverine sample

- The exchange and queues are `ping-pong-pings` / `ping-pong-pongs`, not `pings` / `pongs`, so the sample can't
  collide with other applications on a shared broker (a `pings` queue declared elsewhere without a time to live
  makes RabbitMQ refuse the Ponger's declaration).
- The connection string is named `rabbitmq` (the Aspire name), not `rabbit`, and is in both `appsettings.json` files.
- Spectre.Console is gone; the handlers log. The handlers are pure functions returning `Respond.ToSender(...)`.
- `tye.yaml` is gone: Project Tye is retired. Two terminals do the same job.

## Where it came from

[`src/Samples/PingPongWithRabbitMq`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/PingPongWithRabbitMq)
in JasperFx/wolverine.
