# Ping/Pong over TCP

Two small Wolverine processes talking to each other: the *Pinger* sends a `Ping` every second over Wolverine's
built-in TCP transport, and the *Ponger* answers each one with a `Pong` sent back to whoever sent the `Ping`. No
broker, no database. This is the code behind Wolverine's
[Ping/Pong Messaging with TCP](https://wolverinefx.net/tutorials/ping-pong.html) tutorial, and the `PingHandler`
snippet in [Message Handlers](https://wolverinefx.net/guide/handlers/).

The same pair over RabbitMQ is [PingPongWithRabbitMq](../PingPongWithRabbitMq/).

## Packages and versions

| Package | Version |
|---------|---------|
| WolverineFx | 7.0.0-rc.5 |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.5 |
| xunit.v3 (tests) | 4.0.4 |

Everything targets `net10.0`, set once in [Directory.Build.props](Directory.Build.props).

## Running it

Nothing to start first. In two terminals, the Ponger first:

```bash
cd PingPong/Ponger
dotnet run
```

```bash
cd PingPong/Pinger
dotnet run
```

The Pinger listens on port 5580 and sends to 5581, where the Ponger listens. The Pinger logs `Sending Ping #1`,
`Received Pong #1` and so on; the Ponger logs `Got Ping #1`. Stop the Ponger for a few seconds and start it again:
the Pinger's pings wait in its outgoing queue and go out once the Ponger is back.

`dotnet run -- describe` in either folder shows Wolverine's view of the application: its listeners, its handlers and
where each message type is routed.

## Testing it

From this folder, whose `global.json` puts `dotnet test` on Microsoft.Testing.Platform:

```bash
dotnet test --solution PingPong.slnx
```

[PingPongTests.cs](PingPong.Tests/PingPongTests.cs) starts **both** applications in the test process from their own
`Program`, ports and all, and uses one Wolverine tracked session across the two hosts (`AlsoTrack()`,
`IncludeExternalTransports()`) to prove that the Pinger's pings come back as pongs, and that a `Ping(1000)` sent
from the Pinger is handled by the Ponger and answered with `Pong(1000)`. `PingHandler` is a pure function, so one
test calls it with no host at all.

[ApplicationHost.cs](PingPong.Tests/ApplicationHost.cs) is how a worker application's `Program` is started in a test:
it runs the entry point until the `IHost` is built, the way `WebApplicationFactory` does for a web application,
and hands the host to the test.

## Walkthrough

1. [Messages/Messages.cs](Messages/Messages.cs): the two messages, in a small library both applications reference.
2. [Pinger/Program.cs](Pinger/Program.cs): listen on 5580, route `Ping` to port 5581, and start the `Worker`.
3. [Pinger/Worker.cs](Pinger/Worker.cs): a `BackgroundService` that publishes a `Ping` every second. `IMessageBus`
   is a scoped service, so it makes a scope of its own.
4. [Ponger/Program.cs](Ponger/Program.cs): listen on 5581. That's all.
5. [Ponger/PingHandler.cs](Ponger/PingHandler.cs): returns `Respond.ToSender(new Pong(...))`. Wolverine puts the
   sender's reply address on every message, so the Ponger needs no route to the Pinger.
6. [Pinger/PongHandler.cs](Pinger/PongHandler.cs): logs each `Pong`.

Both `Program.cs` files set `opts.ApplicationAssembly` only because the tests run the two applications in one
process, where Wolverine's inferred application assembly is shared by every host.

### What changed from the Wolverine sample

- The messages are records, and the hosts use `Host.CreateApplicationBuilder()`.
- `PingHandler` returns `Respond.ToSender(...)` rather than taking `IMessageContext` and calling
  `RespondToSenderAsync()`. The `sample_pinghandler` region in Wolverine's Message Handlers page introduced it as an
  example of injecting `IMessageContext`, so that page's sentence before the snippet wants a small edit.
- The `Worker` uses a `PeriodicTimer`, and the `PongHandler` takes the `ILogger` Wolverine passes in for the message.

## Where it came from

[`src/Samples/PingPong`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/PingPong) in JasperFx/wolverine.
