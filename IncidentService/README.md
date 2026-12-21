# IncidentService

A headless help desk service built with CQRS and event sourcing on Wolverine and Marten: log an incident
(start a stream), categorise it and close it (the aggregate handler workflow over HTTP), and archive it three
days after it closes (a scheduled message). It is the application the Wolverine tutorial
[Event Sourcing and CQRS with Marten](https://wolverinefx.net/tutorials/cqrs-with-marten.html) walks through,
`CategoriseIncident` is the example in [Railway Programming](https://wolverinefx.net/tutorials/railway-programming.html),
and its tests are the code in [Testing a Critter Stack Application](https://jasperfx.net/tutorials/testing/).

It also runs under .NET Aspire. The [AppHost](AppHost/) starts PostgreSQL, RabbitMQ, this service and a small
[CustomerPortal](CustomerPortal/) service that reports problems over RabbitMQ, which is the application in
[The Critter Stack on .NET Aspire](https://jasperfx.net/tutorials/aspire/).

## Packages

| Package | Version |
|---------|---------|
| WolverineFx.Http.Marten (brings WolverineFx, WolverineFx.Marten, Marten) | 7.2.0 |
| WolverineFx.RuntimeCompilation | 7.2.0 |
| WolverineFx.RabbitMQ | 7.2.0 |
| WolverineFx.ServiceDefaults | 7.2.0 |
| Aspire.Hosting.PostgreSQL, Aspire.Hosting.RabbitMQ (AppHost), Aspire.Hosting.Testing (tests) | 13.6.5 |
| JasperFx.Aspire (AppHost) | 3.34.0 |
| WolverineFx.Bobcat.Http, Bobcat, Bobcat.Xunit, Bobcat.Generators (tests) | 7.2.0, 1.5.2 |
| Alba (tests) | 9.0.1 |
| xunit.v3 (tests) | 4.0.4 |

Versions live in [Directory.Build.props](Directory.Build.props).

## Running it

There are two ways to run it. Either way needs Docker.

**Under .NET Aspire**, which starts PostgreSQL and RabbitMQ itself, then both services, and opens the Aspire
dashboard:

```bash
dotnet run --project AppHost
```

**By itself**, with PostgreSQL and RabbitMQ from the repository's [docker-compose.yml](../docker-compose.yml):

```bash
docker compose up -d postgresql rabbitmq
dotnet run --project IncidentService
```

The service creates the `incident_service` database and its schema (`incidents`) on startup, and listens on
`http://localhost:5109`:

```bash
# Log an incident: 201, with the new id and its URL
curl -s -X POST http://localhost:5109/api/incidents -H 'content-type: application/json' \
  -d '{"customerId":"6f1c4e5a-0000-0000-0000-000000000001","contact":{"contactChannel":"Email","emailAddress":"ann@example.com"},"description":"It is broken","loggedBy":"6f1c4e5a-0000-0000-0000-000000000002"}'

# Read it back
curl -s http://localhost:5109/api/incidents/<id>

# Categorise it. Version is the stream version you last saw: 1 after logging
curl -s -X POST http://localhost:5109/api/incidents/<id>/category -H 'content-type: application/json' \
  -d '{"category":"Database","categorisedBy":"6f1c4e5a-0000-0000-0000-000000000002","version":1}'

# Close it, which also schedules ArchiveIncident for three days from now
curl -s -X POST http://localhost:5109/api/incidents/<id>/close -H 'content-type: application/json' \
  -d '{"closedBy":"6f1c4e5a-0000-0000-0000-000000000002","version":2}'
```

## Testing it

```bash
dotnet test --solution IncidentService.slnx
```

Two test projects against the docker-compose PostgreSQL database, and a third that starts its own
infrastructure. The first two turn the RabbitMQ transport off, so they need only PostgreSQL.

**IncidentService.Tests** (26 tests) shares one host and runs its tests one at a time:

- `handlers_without_a_host` calls the endpoints and handlers as plain functions, with `TestMessageContext` standing
  in for the message bus. No host and no database.
- `the_open_incidents_view` reads the asynchronous `IncidentSummary` projection, with the three ways to wait for
  Marten's async daemon first.
- `when_closing_an_incident` wraps an Alba request in a Wolverine tracked session: the customer is told, the archive
  is scheduled, and three days pass with `PlayScheduledMessagesAsync(advanceBy:)`.
- `when_logging_an_incident` is the tutorial's: a plain unit test of the pure `LogIncidentEndpoint.Post()`, and Alba
  end to end tests through the `AppFixture` and `IntegrationContext` the tutorial builds.
- `IncidentSpecs` says the same lifecycle as [Bobcat](https://wolverinefx.net/guide/testing-with-bobcat)
  specifications: given these events, when this is posted, then these events and this response. They cover the
  `Validate()` refusal, the optimistic concurrency check (409), the conditional append in `CloseIncident`, and the
  scheduled archive, run with `WhenScheduledMessagesAreExecuted()` instead of waiting three days, and the open
  incidents list, read with `WhenReading`, which waits for the async daemon itself.

**IncidentService.ParallelTests** (8 tests) runs its test classes in parallel on an Alba `AlbaHostPool`: up to four
hosts, each with a Marten schema (`incidents_0` to `incidents_3`) and an email gateway of its own. A test rents a
host, has it to itself, and the pool resets its data when the test returns it. See `IncidentHosts.cs`.

**IncidentService.AspireTests** (2 tests) uses the AppHost as its test infrastructure: an assembly fixture starts
the AppHost's PostgreSQL and RabbitMQ containers through `Aspire.Hosting.Testing`, and Alba runs the service in
process with their connection strings. One test goes through HTTP, the other through the real RabbitMQ queue
inside a Wolverine tracked session. Nothing from docker-compose is needed. See `AspireInfrastructure.cs`.

## Walkthrough

1. [Program.cs](IncidentService/Program.cs): Marten with an `Inline` snapshot of `Incident`, Wolverine with
   `AutoApplyTransactions()`, Wolverine.HTTP, and `RunJasperFxCommands`.
2. [Incident.cs](IncidentService/Incident.cs): the events and the `Incident` aggregate Marten builds from them.
3. [LogIncident.cs](IncidentService/LogIncident.cs): a pure function that starts a stream and returns a
   `CreationResponse`.
4. [CategoriseIncident.cs](IncidentService/CategoriseIncident.cs): `[Aggregate]` on an HTTP endpoint (Marten's
   `FetchForWriting`, with the command's `Version` for optimistic concurrency) and a `Validate()` method for the sad
   path.
5. [CloseIncident.cs](IncidentService/CloseIncident.cs): returns the updated aggregate as the response, the events to
   append, and a message scheduled for three days later, or nothing at all when the incident is already closed.
   It also publishes `NotifyCustomer`, whose handler in [NotifyCustomer.cs](IncidentService/NotifyCustomer.cs) calls
   the email provider through `IEmailGateway` and schedules itself again if the provider refuses.
6. [ArchiveIncident.cs](IncidentService/ArchiveIncident.cs): a message handler on the same workflow
   (`[WriteAggregate]`), returning Marten's `Archived` event.
7. [GetIncident.cs](IncidentService/GetIncident.cs): `[ReadAggregate]`, which reads through `FetchLatest()` and answers
   404 for an unknown id.
8. [IncidentSummary.cs](IncidentService/IncidentSummary.cs) and
   [GetOpenIncidents.cs](IncidentService/GetOpenIncidents.cs): the list of open incidents, an `Async` projection that
   Marten's async daemon builds in the background.
9. [IncidentService.Tests](IncidentService.Tests/): `IntegrationContext.cs` (the fixture), then the tests.
10. [IncidentService.ParallelTests](IncidentService.ParallelTests/): the host pool.
11. [AppHost/Program.cs](AppHost/Program.cs): the Aspire AppHost. PostgreSQL and RabbitMQ as resources, a startup
    gate that runs `resources setup` before the service starts, and the Critter Stack's command line verbs on the
    dashboard.
12. [ReportProblem.cs](IncidentService/ReportProblem.cs) and [CustomerPortal](CustomerPortal/): a second service
    that publishes `ReportProblem` to a RabbitMQ queue, and the handler here that starts an incident from it.
13. [IncidentService.AspireTests](IncidentService.AspireTests/): the AppHost as test infrastructure.

## Where it came from

[`src/Samples/IncidentService`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/IncidentService) in
JasperFx/wolverine. Every documentation region it had is still here, under the same name. What changed on the way:

- The close endpoint moved from `/api/incidents/close/{id}` to `/api/incidents/{incidentId}/close`, beside
  `/category`.
- `ArchiveIncident` was a handler that took `IDocumentSession`; it is now a pure `[WriteAggregate]` handler.
  `GetIncident` uses `[ReadAggregate]` instead of calling `FetchLatest()` itself.
- `Incident` now applies `IncidentCategorised`, so a categorised incident has its `Category`.
- The prioritise, assign, respond, resolve and acknowledge commands in the old `IncidentService.cs` had no endpoint
  or handler that Wolverine could find (an `internal` class), so they are gone; their events stay, because the
  aggregate in the tutorial applies them.
- The async daemon is back, for `IncidentSummary`, the one asynchronous projection.
- `event_model_specs.cs`, a Wolverine regression test for the Event Model export (GH-5004), stays in Wolverine's own
  test suites rather than in a sample.
