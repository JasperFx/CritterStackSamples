# Wolverine and Apache Pulsar under .NET Aspire

An Aspire AppHost that starts a standalone Pulsar broker with `AddPulsar()` from Wolverine's own
`WolverineFx.Aspire.Hosting.Pulsar` package, and a Wolverine service that finds that broker by the name of its
connection string with `UsePulsarUsingNamedConnection("pulsar")`. The service publishes a ping to a Pulsar topic
and handles it from the same topic. It goes with the
[Pulsar transport page](https://wolverinefx.io/guide/messaging/transports/pulsar.html) and
[Aspire Integration](https://wolverinefx.io/guide/aspire.html) in the Wolverine docs.

## Packages and versions

| Package | Version | Used by |
|---------|---------|---------|
| WolverineFx.Pulsar, WolverineFx.Http | 7.0.0-rc.6 | Pinger |
| WolverineFx.ServiceDefaults | 7.0.0-rc.6 | Pinger |
| WolverineFx.Aspire.Hosting.Pulsar | 7.0.0-rc.6 | AppHost |
| Aspire.AppHost.Sdk | 13.6.5 | AppHost |
| Alba | 9.0.0 | tests |
| xunit.v3 | 4.0.4 | tests |

All set in [Directory.Build.props](Directory.Build.props), except the Aspire SDK version, which is in the
AppHost's `<Project Sdk="...">` line.

## Running it

With Docker running, start the AppHost. It starts its own Pulsar container, so nothing from this repository's
docker-compose.yml is needed:

```bash
cd AppHost
dotnet run
```

The dashboard opens at http://localhost:15191 (the login link with its token is in the console output). Once the
`pinger` resource is healthy:

```bash
curl -X POST http://localhost:5291/pings    # publishes a ping through Pulsar
curl http://localhost:5291/pings            # {"handled":1}
```

The trace for the request, the publish to Pulsar and the handler shows up under Traces on the dashboard.

The pinger runs without Aspire too. Its `appsettings.json` points `ConnectionStrings:pulsar` at the repository's
docker-compose broker:

```bash
docker compose up -d pulsar          # from the repository root
cd Pinger && dotnet run
```

## Testing it

```bash
docker compose up -d pulsar          # from the repository root
cd AspireWithPulsar
dotnet test --solution AspireWithPulsar.slnx
```

The tests don't start the AppHost. They run the pinger in process with Alba, give it the
`ConnectionStrings:pulsar` value the AppHost would inject, and point it at the docker-compose broker. One test
posts to `/pings` inside a tracked session and waits until the ping has gone through Pulsar and been handled;
the other checks `/health` (Wolverine's runtime, listener and transport checks) and `/alive`.

## Walkthrough

1. [AppHost/Program.cs](AppHost/Program.cs): `AddPulsar("pulsar")`, then `WithReference(pulsar)` and
   `WaitFor(pulsar)` on the pinger, and `WithHttpHealthCheck("/health")`.
2. [Pinger/Program.cs](Pinger/Program.cs): `UseWolverineFromAspire()` (the Critter Stack's OpenTelemetry and
   health checks, then `UseWolverine()`), `UsePulsarUsingNamedConnection("pulsar")`, and why the listener uses
   `BeginAtEarliest()`.
3. [Pinger/Pings.cs](Pinger/Pings.cs): the Wolverine.Http endpoints. `POST /pings` returns the response body
   and the `Ping` as a cascading message, so it never touches `IMessageBus`.
4. [AspireWithPulsar.Tests](AspireWithPulsar.Tests/): the Alba fixture and the tracked session.

The docs regions `sample_aspire_pulsar_apphost` and `sample_aspire_pulsar_service_setup` are in the first two
files.

## Where it came from

`src/Samples/AspireWithPulsar` in [JasperFx/wolverine](https://github.com/JasperFx/wolverine). The service now
calls `UseWolverineFromAspire()` from `WolverineFx.ServiceDefaults` in place of the shared hand-written service
defaults project, and its Minimal API lambdas became Wolverine.Http endpoints.
