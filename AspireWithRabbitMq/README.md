# Wolverine and RabbitMQ under .NET Aspire, with your own service defaults

An Aspire AppHost that starts RabbitMQ with `AddRabbitMQ()` and two Wolverine services that find it by the name of
its connection string with `UseRabbitMqUsingNamedConnection("rabbitmq")`. The pinger sends a numbered ping every
second through a `pings` exchange, the ponger answers each with a pong through a `pongs` queue.

This is also the sample with a **hand-written service defaults project**, the kind the Aspire template gives you,
registering Wolverine's `ActivitySource` and `Meter` itself. The other Aspire samples here use the
`WolverineFx.ServiceDefaults` package instead (`UseWolverineFromAspire()`), which is the simpler choice on
Wolverine 7. It goes with [Aspire Integration](https://wolverinefx.io/guide/aspire.html) ("Writing your own service
defaults") and the [RabbitMQ transport page](https://wolverinefx.io/guide/messaging/transports/rabbitmq/) in the
Wolverine docs.

## Packages and versions

| Package | Version | Used by |
|---------|---------|---------|
| WolverineFx.RabbitMQ | 7.0.0-rc.6 | Pinger, Ponger |
| OpenTelemetry.* (exporter, hosting, ASP.NET Core and HttpClient instrumentation) | 1.20.x | ServiceDefaults |
| Aspire.AppHost.Sdk, Aspire.Hosting.RabbitMQ | 13.6.5 | AppHost |
| Alba | 9.0.0 | tests |
| xunit.v3 | 4.0.4 | tests |

The Wolverine, Alba and Aspire versions are set in [Directory.Build.props](Directory.Build.props), except the
Aspire SDK version, which is in the AppHost's `<Project Sdk="...">` line.

## Running it

With Docker running, start the AppHost. It starts its own RabbitMQ container, with the management UI, so nothing
from this repository's docker-compose.yml is needed:

```bash
cd AppHost
dotnet run
```

The dashboard opens at http://localhost:15180 (the login link with its token is in the console output). Once
`pinger` and `ponger` are healthy, their console logs on the dashboard show `Sent ping #n`, `Got ping #n, sending
pong` and `Got pong #n` every second, and Traces shows each ping and pong crossing from one service to the other.
The management UI is linked from the `rabbitmq` resource.

Each service runs without Aspire too. Their `appsettings.json` point `ConnectionStrings:rabbitmq` at the
repository's docker-compose broker:

```bash
docker compose up -d rabbitmq        # from the repository root
cd Ponger && dotnet run              # and Pinger in a second terminal
```

## Testing it

```bash
docker compose up -d rabbitmq        # from the repository root
cd AspireWithRabbitMq
dotnet test --solution AspireWithRabbitMq.slnx
```

The tests don't start the AppHost. They run both services in process with Alba, give them the
`ConnectionStrings:rabbitmq` value the AppHost would inject, and point them at the docker-compose broker. The
once-a-second loop is taken out of the pinger so the tests send their own ping. One test sends a ping inside a
tracked session that follows both services and waits for the ping and its pong; the other checks `/health` and
`/alive` on both. The two services both have a `Program` class, so the test project references them with
`extern alias`.

## Walkthrough

1. [AppHost/Program.cs](AppHost/Program.cs): `AddRabbitMQ("rabbitmq").WithManagementPlugin()`, then
   `WithReference`, `WaitFor` and `WithHttpHealthCheck("/health")` on both services.
2. [ServiceDefaults/Extensions.cs](ServiceDefaults/Extensions.cs): the hand-written service defaults.
   OpenTelemetry for `AddSource("Wolverine")` and `AddMeter("Wolverine")` (the meter is named exactly `Wolverine`
   from 7.0 on), OTLP export only when the AppHost sets `OTEL_EXPORTER_OTLP_ENDPOINT`, and `/health` and `/alive`.
3. [Pinger/Program.cs](Pinger/Program.cs) and [Ponger/Program.cs](Ponger/Program.cs): the named connection,
   `AutoProvision()`, and the exchange, queue and binding each side declares.
4. [Ponger/PingHandler.cs](Ponger/PingHandler.cs): returns the `PongMessage`, which Wolverine cascades to the
   `pongs` queue. [Pinger/PingerService.cs](Pinger/PingerService.cs) is the one place that uses `IMessageBus`,
   because a hosted service has nothing to return a message from.
5. [Messages/Messages.cs](Messages/Messages.cs): the two message types both services share.
6. [AspireWithRabbitMq.Tests](AspireWithRabbitMq.Tests/): two Alba hosts in one fixture, and `AlsoTrack()` to
   follow a message across both.

Docs regions: `sample_aspire_service_defaults` in `ServiceDefaults/Extensions.cs`,
`sample_aspire_rabbitmq_pinger_setup` in `Pinger/Program.cs` and `sample_aspire_rabbitmq_ponger_setup` in
`Ponger/Program.cs`.

## Where it came from

`src/Samples/AspireWithRabbitMq` in [JasperFx/wolverine](https://github.com/JasperFx/wolverine), plus
`src/Samples/AspireServiceDefaults`, the service defaults library every Wolverine Aspire sample used to share. It
is now this sample's own `ServiceDefaults` project, so the sample stands alone, and the other Aspire samples use
`WolverineFx.ServiceDefaults` in its place. The message types the two services each declared moved to a shared
`Messages` project.
