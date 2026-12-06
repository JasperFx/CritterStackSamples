# Wolverine with Amazon SQS and SNS on LocalStack, under .NET Aspire

An Aspire AppHost that starts LocalStack with `AddLocalStack()` from Wolverine's own
`WolverineFx.Aspire.Hosting.LocalStack` package, and a Wolverine service that reaches SQS and SNS through it by
the name of the connection string, `UseAmazonSqsTransportUsingNamedConnection("aws")` and
`UseAmazonSnsTransportUsingNamedConnection("aws")`. A ping goes out through an SQS queue; its handler cascades a
pong that goes out through an SNS topic and comes back through the SQS queue subscribed to it. It goes with the
[Amazon SQS transport page](https://wolverinefx.io/guide/messaging/transports/sqs/) and
[Aspire Integration](https://wolverinefx.io/guide/aspire.html) in the Wolverine docs.

## Packages and versions

| Package | Version | Used by |
|---------|---------|---------|
| WolverineFx.AmazonSns (brings WolverineFx.AmazonSqs), WolverineFx.Http | 7.0.0-rc.6 | Pinger |
| WolverineFx.ServiceDefaults | 7.0.0-rc.6 | Pinger |
| WolverineFx.Aspire.Hosting.LocalStack | 7.0.0-rc.6 | AppHost |
| Aspire.AppHost.Sdk | 13.6.5 | AppHost |
| Alba | 9.0.0 | tests |
| xunit.v3 | 4.0.4 | tests |

All set in [Directory.Build.props](Directory.Build.props), except the Aspire SDK version, which is in the
AppHost's `<Project Sdk="...">` line.

## Running it

With Docker running, start the AppHost. It starts its own LocalStack container, so nothing from this repository's
docker-compose.yml is needed:

```bash
cd AppHost
dotnet run
```

The dashboard opens at http://localhost:15192 (the login link with its token is in the console output). Once the
`pinger` resource is healthy:

```bash
curl -X POST http://localhost:5292/pings    # a ping through SQS, a pong back through SNS
curl http://localhost:5292/pings            # {"received":1}, the pongs received
```

The pinger runs without Aspire too. Its `appsettings.json` points `ConnectionStrings:aws` at the repository's
docker-compose LocalStack:

```bash
docker compose up -d localstack      # from the repository root
cd Pinger && dotnet run
```

## Testing it

```bash
docker compose up -d localstack      # from the repository root
cd AspireWithLocalStack
dotnet test --solution AspireWithLocalStack.slnx
```

The tests don't start the AppHost. They run the pinger in process with Alba, give it the `ConnectionStrings:aws`
value the AppHost would inject, and point it at the docker-compose LocalStack. One test posts to `/pings` inside a
tracked session and waits for both trips, the ping through SQS and the pong through SNS; the other checks `/health`
and `/alive`.

## Walkthrough

1. [AppHost/Program.cs](AppHost/Program.cs): `AddLocalStack("aws")`, then `WithReference(aws)` (which also sets
   `AWS_ENDPOINT_URL`, `AWS_REGION` and placeholder credentials) and `WaitFor(aws)` on the pinger.
2. [Pinger/Program.cs](Pinger/Program.cs): `UseWolverineFromAspire()`, both named connections, and the routing:
   `Ping` to an SQS queue, `Pong` to an SNS topic with an SQS queue subscribed.
3. [Pinger/Pings.cs](Pinger/Pings.cs): the Wolverine.Http endpoints and the two handlers. `PingHandler` returns
   the `Pong`, which Wolverine cascades through SNS.
4. [AspireWithLocalStack.Tests](AspireWithLocalStack.Tests/): the Alba fixture and the tracked session.

The docs regions `sample_aspire_localstack_apphost` and `sample_aspire_localstack_service_setup` are in the first
two files.

## Where it came from

`src/Samples/AspireWithLocalStack` in [JasperFx/wolverine](https://github.com/JasperFx/wolverine). The service now
calls `UseWolverineFromAspire()` from `WolverineFx.ServiceDefaults` in place of the shared hand-written service
defaults project, and its Minimal API lambdas became Wolverine.Http endpoints.
