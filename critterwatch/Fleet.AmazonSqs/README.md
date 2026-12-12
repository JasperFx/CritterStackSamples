# Fleet.AmazonSqs — CritterWatch over Amazon SQS

A standalone **CritterWatch** monitoring console watching the Trip fleet over **Amazon SQS**, with all event
storage on **Marten / Postgres**. SQS is LocalStack, the AWS emulator, started by Wolverine's own Aspire
resource. Everything is provisioned by a .NET Aspire AppHost: clone, open `Fleet.AmazonSqs.sln`, press **F5**.

This is the RabbitMQ flagship (`../Fleet.RabbitMq`) with the transport swapped to SQS and the Trip trio only
(no Incidents group). It was pulled from the first round of samples because its Aspire battery was red
([#5](https://github.com/JasperFx/CritterStackSamples/issues/5)): LocalStack was a hand-rolled container
bound to host port 4566, which collides with any other LocalStack on the machine. Wolverine's
`AddLocalStack()` resource binds a random host port and hands it to the services as a named connection, which
is what the sample uses now.

## What's in the box

| Project | Role |
|---------|------|
| `AppHost` | .NET Aspire host. Provisions **LocalStack** (SQS) + **Postgres** and launches everything below. The F5 surface. |
| `CritterWatchConsole` | The standalone monitoring dashboard. `AddCritterWatch(...)` + `UseCritterWatch()`. Owns its own Postgres store; listens for the fleet on the SQS control queue. |
| `TripMessages` | Shared command/event contracts for the Trip trio. |
| `TripService` | Event-sourced Marten service. Owns the `Trip` aggregate + three async projections + a no-op subscription. Monitored. |
| `TripPublisher` | Console driver — synthesizes trip traffic and keeps it flowing via the `ContinueTrip` ping-pong. Monitored. |
| `RepairShop` | Second Marten service. Handles `RepairRequested` from TripService and replies `RepairsCompleted`. Monitored. |
| `Fleet.Common` | One tiny helper: resolves the Postgres connection for the Marten event stores from Aspire config (or a localhost fallback). The SQS endpoint is Wolverine's named connection `aws` (`UseAmazonSqsTransportUsingNamedConnection`). |
| `Tests` | `Aspire.Hosting.Testing` smoke battery — boots the AppHost and asserts the console is up and the fleet registers. |

## The SQS control channel (the wiring to copy)

**AppHost** (`AppHost/Program.cs`):

```csharp
// WolverineFx.Aspire.Hosting.LocalStack: SQS + SNS on a random host port, health-checked,
// injected into each referencing project as ConnectionStrings__aws
var aws = builder.AddLocalStack("aws");

builder.AddProject<Projects.TripService>("TripService")
    .WithReference(aws).WaitFor(aws)
    .WithReference(db).WaitFor(db)
    .WaitFor(console);
```

**Console side** (`CritterWatchConsole/Program.cs`):

```csharp
opts.UseAmazonSqsTransportUsingNamedConnection("aws").AutoProvision();

opts.ListenToSqsQueue("critterwatch")       // THE shared control/telemetry queue
    .ListenOnlyAtLeader()                   // one console node owns it (no split-brain)
    .ProcessInParallelWithNativeAcks();
```

**Monitored side** (every service's `Program.cs`):

```csharp
opts.UseAmazonSqsTransportUsingNamedConnection("aws").UseConventionalRouting().AutoProvision();
opts.ListenToSqsQueue("trip_service");      // this service's own inbound control queue

opts.AddCritterWatchMonitoring(
    "sqs://critterwatch".ToUri(),           // -> the console's shared queue (telemetry/registration)
    "sqs://trip_service".ToUri());          // -> this service's queue (commands route back here)
```

An SQS endpoint URI is `sqs://{queueName}`, with no `queue/` segment as RabbitMQ has. Each service uses a
distinct second queue: `trip_service`, `trip_publisher`, `repair_shop`.

## Connection resolution

Every project connects with `opts.UseAmazonSqsTransportUsingNamedConnection("aws")`, so Wolverine reads the `aws`
connection string from configuration: `ConnectionStrings__aws`, LocalStack's gateway that Aspire's
`.WithReference(aws)` injects, or `http://localhost:4566` from the project's `appsettings.json` when it runs on its
own. `Fleet.Common/SampleConnections.cs` covers the Marten event stores: it reads `ConnectionStrings__critterstore`
and falls back to the localhost docker-compose Postgres.

## Running

- **F5 / Aspire (recommended):** open `Fleet.AmazonSqs.sln`, run `AppHost`. Aspire pulls the LocalStack +
  Postgres images, starts the console, and launches the fleet. Open the `critterwatch` resource's endpoint
  to see the dashboard; the fleet appears under Services after each service's first heartbeat.
- **Standalone:** start a LocalStack on `4566` (`docker compose up -d localstack` from the repository root) and
  a Postgres on `5432`, then `dotnet run` any project.

## Tests

```bash
dotnet test                                   # needs a running Docker daemon (Aspire starts containers)
dotnet test --filter "Category!=DockerRequired"   # skip the container battery
```

`Tests/FleetSmokeTests.cs` boots the AppHost once, asserts `GET /api/critterwatch/about` → 200, then polls
`GET /api/critterwatch/services` until `TripService`, `RepairShop` and `TripPublisher` have registered.

## Packages

Consumes the **published** CritterWatch NuGets (`CritterWatch`, `Wolverine.CritterWatch`) plus
`WolverineFx.AmazonSqs` and `WolverineFx.Aspire.Hosting.LocalStack`. Versions are centrally pinned in
`../Directory.Packages.props` and restore from nuget.org.

## Notes / deviations

- **Trip trio only.** The Incidents group of the RabbitMQ flagship is left out, as the original plan for this
  transport had it.
- **No dead-letter tweak.** The RabbitMQ fleet calls `DisableDeadLetterQueueing()` so the console and the
  services declare the shared queue identically; SQS has no such redeclare check, so the Wolverine defaults stay.
- **No OpenTelemetry exporter wiring**, as in the other fleets.
