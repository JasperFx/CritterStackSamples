# IncidentService

A headless help desk service built with CQRS and event sourcing on Wolverine and Marten: log an incident
(start a stream), categorise it and close it (the aggregate handler workflow over HTTP), and archive it three
days after it closes (a scheduled message). It is the application the Wolverine tutorial
[Event Sourcing and CQRS with Marten](https://wolverinefx.net/tutorials/cqrs-with-marten.html) walks through, and
`CategoriseIncident` is the example in [Railway Programming](https://wolverinefx.net/tutorials/railway-programming.html).

## Packages

| Package | Version |
|---------|---------|
| WolverineFx.Http.Marten (brings WolverineFx, WolverineFx.Marten, Marten) | 7.0.0-rc.6 |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.6 |
| WolverineFx.Bobcat.Http, Bobcat, Bobcat.Xunit, Bobcat.Generators (tests) | 7.0.0-rc.6, 1.3.3 |
| Alba (tests) | 9.0.0 |
| xunit.v3 (tests) | 4.0.4 |

Versions live in [Directory.Build.props](Directory.Build.props).

## Running it

PostgreSQL from the repository's [docker-compose.yml](../docker-compose.yml):

```bash
docker compose up -d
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

11 tests against the same PostgreSQL database:

- `when_logging_an_incident` is the tutorial's: a plain unit test of the pure `LogIncidentEndpoint.Post()`, and Alba
  end to end tests through the `AppFixture` and `IntegrationContext` the tutorial builds.
- `IncidentSpecs` says the same lifecycle as [Bobcat](https://wolverinefx.net/guide/testing-with-bobcat)
  specifications: given these events, when this is posted, then these events and this response. They cover the
  `Validate()` refusal, the optimistic concurrency check (409), the conditional append in `CloseIncident`, and the
  scheduled archive, run with `WhenScheduledMessagesAreExecuted()` instead of waiting three days.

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
6. [ArchiveIncident.cs](IncidentService/ArchiveIncident.cs): a message handler on the same workflow
   (`[WriteAggregate]`), returning Marten's `Archived` event.
7. [GetIncident.cs](IncidentService/GetIncident.cs): `[ReadAggregate]`, which reads through `FetchLatest()` and answers
   404 for an unknown id.
8. [IncidentService.Tests](IncidentService.Tests/): `IntegrationContext.cs` (the fixture), then the tests.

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
- The async daemon is gone: there are no async projections.
- `event_model_specs.cs`, a Wolverine regression test for the Event Model export (GH-5004), stays in Wolverine's own
  test suites rather than in a sample.
