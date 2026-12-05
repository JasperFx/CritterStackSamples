# Wolverine with the Google Cloud Pub/Sub emulator, under .NET Aspire

An Aspire AppHost that starts the gcloud Pub/Sub emulator with `AddPubsubEmulator()` from Wolverine's own
`WolverineFx.Aspire.Hosting.Pubsub` package, and a Wolverine service that finds it by the name of its connection
string with `UsePubsubUsingNamedConnection("wolverine", "pubsub")`. The service publishes a ping to a Pub/Sub topic
and handles it from the same topic. It goes with the
[GCP Pub/Sub transport page](https://wolverinefx.io/guide/messaging/transports/gcp-pubsub/) and
[Aspire Integration](https://wolverinefx.io/guide/aspire.html) in the Wolverine docs.

## Packages and versions

| Package | Version | Used by |
|---------|---------|---------|
| WolverineFx.Pubsub, WolverineFx.Http | 7.0.0-rc.5 | Pinger |
| WolverineFx.ServiceDefaults | 7.0.0-rc.5 | Pinger |
| WolverineFx.Aspire.Hosting.Pubsub | 7.0.0-rc.5 | AppHost |
| Aspire.AppHost.Sdk | 13.6.5 | AppHost |
| Alba | 9.0.0 | tests |
| xunit.v3 | 4.0.4 | tests |

All set in [Directory.Build.props](Directory.Build.props), except the Aspire SDK version, which is in the
AppHost's `<Project Sdk="...">` line.

## Running it

With Docker running, start the AppHost. It starts its own emulator container for the project `wolverine`, so
nothing from this repository's docker-compose.yml is needed:

```bash
cd AppHost
dotnet run
```

The dashboard opens at http://localhost:15193 (the login link with its token is in the console output). Once the
`pinger` resource is healthy:

```bash
curl -X POST http://localhost:5293/pings    # publishes a ping through Pub/Sub
curl http://localhost:5293/pings            # {"handled":1}
```

The pinger runs without Aspire too. Its `appsettings.json` points `ConnectionStrings:pubsub` at the repository's
docker-compose emulator, which also runs the project `wolverine`:

```bash
docker compose up -d gcp-pubsub      # from the repository root
cd Pinger && dotnet run
```

## Testing it

```bash
docker compose up -d gcp-pubsub      # from the repository root
cd AspireWithPubsub
dotnet test --solution AspireWithPubsub.slnx
```

The tests don't start the AppHost. They run the pinger in process with Alba, give it the
`ConnectionStrings:pubsub` value the AppHost would inject, and point it at the docker-compose emulator. One test
posts to `/pings` inside a tracked session and waits until the ping has gone through Pub/Sub and been handled;
the other checks `/health` and `/alive`.

## Walkthrough

1. [AppHost/Program.cs](AppHost/Program.cs): `AddPubsubEmulator("pubsub", projectId: "wolverine")`, then
   `WithReference(pubsub)` (which also sets `PUBSUB_EMULATOR_HOST` and `PUBSUB_PROJECT_ID`) and `WaitFor(pubsub)`.
2. [Pinger/Program.cs](Pinger/Program.cs): `UseWolverineFromAspire()` and
   `UsePubsubUsingNamedConnection("wolverine", "pubsub")`; the project id has to match the AppHost's.
3. [Pinger/Pings.cs](Pinger/Pings.cs): the Wolverine.Http endpoints. `POST /pings` returns the response body
   and the `Ping` as a cascading message.
4. [AspireWithPubsub.Tests](AspireWithPubsub.Tests/): the Alba fixture and the tracked session.

The docs regions `sample_aspire_pubsub_apphost` and `sample_aspire_pubsub_service_setup` are in the first two
files.

## Where it came from

`src/Samples/AspireWithPubsub` in [JasperFx/wolverine](https://github.com/JasperFx/wolverine). The service now
calls `UseWolverineFromAspire()` from `WolverineFx.ServiceDefaults` in place of the shared hand-written service
defaults project, and its Minimal API lambdas became Wolverine.Http endpoints.
