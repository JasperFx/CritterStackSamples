# Wolverine and Kafka under .NET Aspire

An Aspire AppHost that starts Kafka (with Kafka UI) with `AddKafka()`, and two Wolverine services that find it by
the name of its connection string with `UseKafkaUsingNamedConnection("kafka")`. The publisher publishes an
`OrderPlaced` to the `orders` topic every second, and the consumer handles each one. Both use
`UseWolverineFromAspire()` from `WolverineFx.ServiceDefaults` for their OpenTelemetry and health checks. It goes
with [Aspire Integration](https://wolverinefx.io/guide/aspire.html) and the
[Kafka transport page](https://wolverinefx.io/guide/messaging/transports/kafka.html) in the Wolverine docs.

## Packages and versions

| Package | Version | Used by |
|---------|---------|---------|
| WolverineFx.Kafka | 7.0.0-rc.5 | Publisher, Consumer |
| WolverineFx.ServiceDefaults | 7.0.0-rc.5 | Publisher, Consumer |
| Aspire.AppHost.Sdk, Aspire.Hosting.Kafka | 13.6.5 | AppHost |
| Alba | 9.0.0 | tests |
| xunit.v3 | 4.0.4 | tests |

All set in [Directory.Build.props](Directory.Build.props), except the Aspire SDK version, which is in the
AppHost's `<Project Sdk="...">` line.

## Running it

With Docker running, start the AppHost. It starts its own Kafka and Kafka UI containers, so nothing from this
repository's docker-compose.yml is needed:

```bash
cd AppHost
dotnet run
```

The dashboard opens at http://localhost:15181 (the login link with its token is in the console output). Once
`publisher` and `consumer` are healthy, their console logs show `Published order ...` and
`Processing order ...: 1x PRODUCT-n` every second, and Traces shows each order going from one service to the
other. Kafka UI is linked from the `kafka` resource.

Each service runs without Aspire too. Their `appsettings.json` point `ConnectionStrings:kafka` at the repository's
docker-compose broker:

```bash
docker compose up -d kafka           # from the repository root
cd Consumer && dotnet run            # and Publisher in a second terminal
```

## Testing it

```bash
docker compose up -d kafka           # from the repository root
cd AspireWithKafka
dotnet test --solution AspireWithKafka.slnx
```

The tests don't start the AppHost. They run both services in process with Alba, give them the
`ConnectionStrings:kafka` value the AppHost would inject, and point them at the docker-compose broker. The
once-a-second loop is taken out of the publisher so the tests publish their own order. One test publishes an
order inside a tracked session that follows both services and waits until the consumer has handled it; the other
checks `/health` and `/alive` on both. The two services both have a `Program` class, so the test project
references them with `extern alias`.

## Walkthrough

1. [AppHost/Program.cs](AppHost/Program.cs): `AddKafka("kafka").WithKafkaUI()`, then `WithReference`, `WaitFor`
   and `WithHttpHealthCheck("/health")` on both services.
2. [Publisher/Program.cs](Publisher/Program.cs): `UseWolverineFromAspire()`, the named connection,
   `AutoProvision()` and the route to the `orders` topic.
3. [Consumer/Program.cs](Consumer/Program.cs): the listener, with `BeginAtEarliest()` so the first orders aren't
   missed while the consumer joins its group.
4. [Consumer/OrderHandler.cs](Consumer/OrderHandler.cs) and
   [Publisher/PublisherService.cs](Publisher/PublisherService.cs): the handler, and the hosted service that
   publishes through `IMessageBus`, since it has nothing to return a message from.
5. [Messages/Messages.cs](Messages/Messages.cs): the message type both services share.
6. [AspireWithKafka.Tests](AspireWithKafka.Tests/): two Alba hosts in one fixture, and `AlsoTrack()` to follow a
   message across both.

Docs regions: `sample_aspire_kafka_publisher_setup` in `Publisher/Program.cs` and
`sample_aspire_kafka_consumer_setup` in `Consumer/Program.cs`.

## Where it came from

`src/Samples/AspireWithKafka` in [JasperFx/wolverine](https://github.com/JasperFx/wolverine). The services now
call `UseWolverineFromAspire()` from `WolverineFx.ServiceDefaults` in place of the shared hand-written service
defaults project (which lives on in [AspireWithRabbitMq](../AspireWithRabbitMq/)), and the `OrderPlaced` record
the two services each declared moved to a shared `Messages` project.
