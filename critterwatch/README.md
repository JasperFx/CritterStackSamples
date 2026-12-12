# CritterWatch samples

F5-able sample solutions for [CritterWatch](https://jasperfx.net) — the monitoring
and production-management console for the Critter Stack (Wolverine + Marten/Polecat).
Each solution is **self-contained**: clone, open the `.sln`, press **F5**. The Aspire
AppHost provisions every Docker dependency (Postgres / RabbitMQ / SQL Server / Kafka /
Redis / emulators) — no manual `docker compose` step.

## Prerequisites

- .NET 10 SDK
- Docker (running) — Aspire starts the containers for you
- .NET Aspire 13.6 (`Aspire.AppHost.Sdk` 13.6.5, restored from nuget.org by each AppHost)

## Packages

The samples run on CritterWatch **2.0.0** and the Critter Stack it was built against (Wolverine 7,
Marten 10, Polecat 6, Fisher 2, JasperFx 3), all restored from nuget.org — no local feed. The exact
pins are in `Directory.Packages.props`.

Every runnable project carries a `Properties/launchSettings.json` that sets the `Development`
environment: Wolverine 7 expects pre-generated code in `Production`, and these samples generate
their code at runtime. Each monitored service also turns on the event and document metadata
(correlation and causation ids) that CritterWatch's event query, conversation and Document Explorer
views read, since Marten 10, Polecat 6 and Fisher 2 leave it off by default.

## Layout

| Solution | Demonstrates |
|----------|--------------|
| `Fleet.RabbitMq` | Standalone CritterWatch console monitoring a fleet (Trips + Incidents) over RabbitMQ ⭐ flagship |
| `Fleet.AzureServiceBus` / `Fleet.GooglePubSub` / `Fleet.AmazonSqs` | Same fleet over each transport (`Fleet.AmazonSqs`: the Trip trio over SQS on LocalStack) |
| `Fleet.PostgresqlQueues` / `.SqlServerQueues` | DB-backed queue transport (also the standalone Marten / Polecat storage showcases) |
| `Embedded.Sqlite` | **CritterWatch embedded in your own app**, on SQLite — no broker, no database server, no containers |
| `WebService.Http` | Monitoring a Wolverine HTTP service over the HTTP transport |

Shared pins live in `Directory.Packages.props`; shared build settings in
`Directory.Build.props`. Each solution carries an Aspire-launch + route-smoke test
battery (`Aspire.Hosting.Testing`).
