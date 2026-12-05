# CQRSWithMarten

Marten event forwarding with Wolverine: an event appended through the aggregate handler workflow is also published
to Wolverine when the transaction commits, and handled on a durable local queue. The domain is a slice of a
telehealth clinic: providers join a board for a shift, chart after each appointment, and become ready again once the
charting is done. It goes with the Wolverine docs page
[Event Forwarding](https://wolverinefx.net/guide/durability/marten/event-forwarding.html).

## Packages

| Package | Version |
|---------|---------|
| WolverineFx.Http.Marten (brings WolverineFx, WolverineFx.Marten, Marten) | 7.0.0-rc.5 |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.5 |
| Alba (tests) | 9.0.0 |
| xunit.v3 (tests) | 4.0.4 |

Versions live in [Directory.Build.props](Directory.Build.props).

## Running it

PostgreSQL from the repository's [docker-compose.yml](../docker-compose.yml):

```bash
docker compose up -d
dotnet run --project TeleHealth
```

The service creates the `telehealth_sample` database and its schema (`telehealth`) on startup, and listens on
`http://localhost:5081`:

```bash
# A provider (a plain Marten document) and a board (an event stream). Each answers 201 with the new id
curl -s -X POST http://localhost:5081/providers -H 'content-type: application/json' -d '{"firstName":"Larry","lastName":"Bird"}'
curl -s -X POST http://localhost:5081/boards -H 'content-type: application/json' -d '{"name":"Lakers","date":"2026-12-05"}'

# The provider joins the board for a shift
curl -s -X POST http://localhost:5081/shifts -H 'content-type: application/json' -d '{"boardId":"<board>","providerId":"<provider>"}'

# Start charting (the shift is at version 1), then finish it (version 2)
curl -s -X POST http://localhost:5081/shifts/<shift>/charting/start -H 'content-type: application/json' -d '{"version":1}'
curl -s -X POST http://localhost:5081/shifts/<shift>/charting/complete -H 'content-type: application/json' -d '{"version":2}'

# The response said Paused, but the forwarded ChartingFinished has already made the provider Ready again
curl -s http://localhost:5081/shifts/<shift>
```

## Testing it

```bash
dotnet test --solution CQRSWithMarten.slnx
```

Alba scenarios against the same PostgreSQL database. The one that matters is
`finishing_charting_is_forwarded_to_its_handler_and_the_provider_is_ready_again`: it wraps the HTTP request in a
Wolverine tracked session, so it waits for the forwarded event's handler too, then checks that the event went to
`local://charting` and that the handler appended `ProviderReady` to the shift. The others cover the refusals
(`Validate()` methods and `[Entity]`), the 409 for a stale version, and that a refused request forwards nothing.

## Walkthrough

1. [Program.cs](TeleHealth/Program.cs): `UseFastEventForwarding = true` on `IntegrateWithWolverine()`, and the
   Wolverine routing rule that sends `ChartingFinished` to the durable `charting` local queue.
2. [Shifts/ProviderShift.cs](TeleHealth/Shifts/ProviderShift.cs): the events and the `ProviderShift` aggregate.
3. [Shifts/Charting.cs](TeleHealth/Shifts/Charting.cs): the charting endpoints on the aggregate handler workflow
   (`[Aggregate]`, `Validate()`, events returned from the endpoint), and `ChartingFinishedHandler`, the handler the
   forwarded event reaches. It is on the aggregate handler workflow too (`[WriteAggregate]`), and returns the
   `ProviderReady` event to append. (A plain `MartenOps.Append()` would do, except that on Marten 10.0.0-rc.4 it
   leaves the `Inline` snapshot's `Version` at 0: [marten#6230](https://github.com/JasperFx/marten/issues/6230).)
4. [Shifts/StartProviderShift.cs](TeleHealth/Shifts/StartProviderShift.cs): `[Entity]` loads the board and the
   provider named in the request body, then the endpoint starts the shift's stream.
5. [Boards/Board.cs](TeleHealth/Boards/Board.cs) and [Providers/Provider.cs](TeleHealth/Providers/Provider.cs): the
   two endpoints that create what a shift needs.

Two things to know about forwarding, both from the docs page: it publishes after the commit with no ordering
guarantee (use an event subscription when order matters), and the response body is a `ChartingResponse` rather than
the event itself, so the forwarded events and the HTTP responses don't get mixed up. The routing rule in
`Program.cs` is for `ChartingFinished`, so the handler takes `ChartingFinished`. A handler can take
`IEvent<ChartingFinished>` for Marten's metadata instead, but that is a different message type, and the rule for
`ChartingFinished` doesn't route it.

## Where it came from

[`src/Samples/CQRSWithMarten`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/CQRSWithMarten) in
JasperFx/wolverine, cut down to the part that shows event forwarding. Both documentation regions are in
`Program.cs` under their old names:

- `sample_opting_into_wolverine_event_publishing` now registers `Inline` snapshots of `Board` and `ProviderShift`.
  The appointment projections (`AppointmentProjection`, `AppointmentDurationProjection`), the `BoardView`
  multi-stream projection and the async daemon that ran them are gone: none of them was about forwarding.
- `sample_configuring_wolverine_event_subscriptions` is unchanged. In the old sample nothing handled the forwarded
  `ChartingFinished`; here `ChartingFinishedHandler` does, and a test proves it.

Also gone: the separate `TeleHealth.Backend` (a host for the async daemon and a seed command), `TeleHealth.Common`
(folded into the one application project), the MVC controller and the message handler that repeated the charting
endpoint, and `GettingStarted.cs`, which targeted a connection string that didn't exist. `ChartingFinished` now
carries the shift's id, which its handler needs.
