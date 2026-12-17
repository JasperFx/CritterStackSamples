# HotelManagement

A hotel from registration to the emailed folio: guests register, the manager adds rooms, a rolling 180-day booking
window seeds each room's availability, guests search and book (with an authorization hold on their card), check in,
leave the grounds and come back (their phone reports it), check out or are checked out once they have left, and each
stay's folio is settled with the payment gateway and emailed to the guest.

Every decision is a **Dynamic Consistency Boundary** (DCB) decision. A command doesn't load an aggregate. It reads
the events tagged with the room, the guest's email, the booking or the week it is about, decides, and its save fails
if anything inside that boundary was appended after it read. Book Room, for example, reads the room's history and
the guest's registration, two boundaries that no single stream holds.

The behaviour is specified by **175 Bobcat specifications**, 141 of them the examples from the source Event Model.

It goes with these docs:

- Marten, [Dynamic Consistency Boundary](https://martendb.io/events/dcb): tag types, tag queries, stream-identity tags,
  `SingleTagProjection`;
- Wolverine, [Dynamic Consistency Boundary (DCB)](https://wolverinefx.net/guide/durability/marten/event-sourcing.html#dynamic-consistency-boundary-dcb):
  `[DcbModel]` and `Load()` returning an `EventTagQuery`;
- Wolverine, [Specifications with Bobcat](https://wolverinefx.net/guide/testing-with-bobcat.html).

## Packages and versions

Set once in [Directory.Build.props](Directory.Build.props).

| Package | Version |
|---------|---------|
| WolverineFx.Http.Marten, WolverineFx.Kafka, WolverineFx.Bobcat.EventModel, WolverineFx.RuntimeCompilation | 7.2.0 |
| WolverineFx.Bobcat, WolverineFx.Bobcat.Http (specs) | 7.2.0 |
| Marten (through WolverineFx.Marten) | 10.3.1 |
| JasperFx, JasperFx.Events (through WolverineFx) | 3.30.0 |
| Weasel (through Marten) | 10.2.0 |
| Bobcat, Bobcat.Xunit, Bobcat.Generators, Bobcat.EventModel | 1.5.2 |
| Alba | 9.0.1 |
| xunit.v3 | 4.0.4 |

The target framework is `net10.0`.

## Running it

The application needs PostgreSQL and Kafka from the repository's [docker-compose.yml](../docker-compose.yml):

```bash
docker compose up -d            # PostgreSQL on 5433
docker compose up -d kafka      # Kafka on 9092
cd HotelManagement/HotelManagement
dotnet run
```

It creates the `hotel_management_dcb` database and its `hotel` schema on startup, and creates the Kafka topics. It
listens on `http://localhost:5134`.

```bash
curl -X POST http://localhost:5134/api/guests -H 'Content-Type: application/json' \
  -d '{"name":"Ada","email":"ada@example.com","password":"secret"}'

curl -X POST http://localhost:5134/api/rooms -H 'Content-Type: application/json' \
  -d '{"roomNumber":101,"floor":1,"roomType":"Queen","capacity":2,"nightlyRate":120}'

curl http://localhost:5134/api/rooms
```

Availability is seeded when the weekly clock ticks. The clock is another system: it writes raw JSON such as
`{"occurredAt":"2026-12-14"}` to the `week-elapsed` topic. Until a tick arrives, `GET /api/availability` finds no
rooms and Book Room refuses every stay.

The hotel's time zone, checkout time, booking window and grounds are in the `Hotel` section of
[appsettings.json](HotelManagement/appsettings.json). The payment gateway is a sandbox that approves everything,
and the email gateway writes to the log (`Infrastructure/PaymentGateway.cs`, `Infrastructure/EmailGateway.cs`).

## Testing it

The specs need PostgreSQL only. Their fixture turns the external transports off, so they don't need Kafka. Run them
from this folder:

```bash
docker compose up -d
cd HotelManagement
dotnet test --solution HotelManagement.slnx
```

All the specs share one host and run one at a time, because each one resets the event store first.

- **141 specs are the source model's examples**, one each, named with the example's title (for example
  `refuses_a_stay_that_ends_more_than_180_days_out`).
- **8 specs** cover the GET endpoints and views that the examples don't reach.
- **26 specs** cover what the examples leave out:
  - each command's consistency boundary (`ThenTheConsistencyBoundaryIs`, `ThenAConcurrentEventWouldNotConflict`);
  - two races, one of them Book Room losing the room after the card hold was placed;
  - the checkout timer per stay;
  - the cascades through event forwarding;
  - the folio mailer's retry 15 minutes later;
  - six specs where Kafka refuses an integration event;
  - two raw-JSON contract tests for the inbound topics.

## The DCB design

### Tags

Four strong-typed tags in [Tags.cs](HotelManagement/Tags.cs), registered in [Program.cs](HotelManagement/Program.cs):

| Tag | Wraps | What it bounds |
|-----|-------|----------------|
| `GuestEmail` | `string` | a guest: registration, check-ins, whereabouts |
| `RoomNumber` | `int` | a room: added, availability rolled, booked, readied, checked out |
| `BookingId` | `Guid` | a booking from `RoomBooked` to `FolioSent` |
| `BookingWeek` | `string` (the Monday's ISO date) | the booking window's weekly extension |

Events carry tags as `[DcbTag]` members, for example `RoomBooked`'s `BookingId` and `RoomNumber`. A tag's inner value
must be a `string`, `Guid`, `int`, `long` or `short`, so `BookingWeek` keeps its date as text.

### A stream-identity tag

`BookingId` is registered with `.AsStreamIdentity()`. Each booking's events go to one stream per booking, and they
are still tagged for the boundaries. So `Folio` is a plain `Snapshot<Folio>` and `BookingLookup` is a
`SingleStreamProjection`, while the room-keyed views (`RoomInventory`, `AvailabilityHorizon`, `RoomAvailability`)
are `SingleTagProjection<T, RoomNumber>`.

### Boundaries

Each command's `Load()` returns an `EventTagQuery`, and a `[BoundaryAggregate]` decider (`*Decision.cs`) is built from
the events it returns. The decider is passed to the endpoint or handler as a `[DcbModel]` parameter. Each tag is
narrowed to the event types the decision needs, so the boundary doesn't conflict with unrelated events that carry the
same tag. Book Room's boundary:

```csharp
EventTagQuery
    .For(command.RoomNumber).AndEventsOfType<RoomAdded, RoomBooked, CheckedOut>()
    .Or(command.Email).AndEventsOfType<Registered>();
```

A lost race surfaces as `DcbConcurrencyException`. Each slice chooses how to handle it:

- Register retries with `[RetryNow]`, decides again and answers 409;
- Settle Folio retries through `Configure(HandlerChain)`, and also retries gateway errors;
- Book Room has no retry: `OnCommitFailed` answers 409 and sends `VoidCardHold` to release the hold.

### The Event Model in code

Each chapter declares its slices in a `*Model.cs` file (`EventModelDefinition`): commands with `Decides<T>().ByTag<T>()`,
events with `TaggedBy<T>()`, rules, refusals, automations, translations, and every message's delivery guarantee.
The source model's examples are attached from `Examples/`. `dotnet run -- describe-event-model` reports the model
against the code (`--mermaid` for a diagram).

### Delivery choices

These are per-route choices from the interview ([INTERVIEW-LOG.md](INTERVIEW-LOG.md), rounds 5 to 7 and 9), not defaults:

- Local queues are durable (`UseDurableLocalQueues()`), because the automations' messages are declared AtLeastOnce.
- The five integration events are published as raw JSON to their Kafka topics. They use the durable outbox
  (`.UseDurableOutbox()`) on those routes only, so they are committed with the slice's events, and are partitioned by
  booking. A sending-failure rule (`Infrastructure/IntegrationDelivery.cs`) retries three times, then pauses the
  topic.
- `week-elapsed` is processed inline, so Kafka's offset is committed after the handler runs.
- `position-updated` is buffered, and it is partitioned by guest email so that each guest's positions are handled in
  order.

Whether a route needs the durable outbox is a decision for your application. This sample doesn't make it a default.

## Walkthrough

Paths are relative to `HotelManagement/HotelManagement/`.

1. **[Program.cs](HotelManagement/Program.cs)**: tag registration, projections and their lifecycles, Kafka listeners
   and publishing rules.
2. **[Tags.cs](HotelManagement/Tags.cs)**: the four tag types.
3. **Decider endpoints.** Each is a command, a `Load()` boundary, `Validate` refusals and a pure `Post`/`Handle`:
   - [Bookings/BookRoom.cs](HotelManagement/Bookings/BookRoom.cs) with
     [BookRoomDecision.cs](HotelManagement/Bookings/BookRoomDecision.cs): two-tag boundary, the card hold as a
     `[WolverineBefore]` step, and `OnCommitFailed`;
   - [Guests/Register.cs](HotelManagement/Guests/Register.cs), [Rooms/AddRoom.cs](HotelManagement/Rooms/AddRoom.cs),
     [Rooms/ReadyRoom.cs](HotelManagement/Rooms/ReadyRoom.cs), [Stays/CheckIn.cs](HotelManagement/Stays/CheckIn.cs),
     [Stays/CheckOut.cs](HotelManagement/Stays/CheckOut.cs);
   - message handlers deciding the same way: [Availability/ExtendBookingWindow.cs](HotelManagement/Availability/ExtendBookingWindow.cs),
     [Availability/RollAvailability.cs](HotelManagement/Availability/RollAvailability.cs),
     [Stays/CheckOutDepartedGuest.cs](HotelManagement/Stays/CheckOutDepartedGuest.cs),
     [Folios/SettleFolio.cs](HotelManagement/Folios/SettleFolio.cs) (gateway idempotency keys, per-handler retries),
     [Folios/RecordFolioSent.cs](HotelManagement/Folios/RecordFolioSent.cs).
4. **Projections:**
   - [Availability/RoomAvailabilityProjection.cs](HotelManagement/Availability/RoomAvailabilityProjection.cs): one
     document per room with night ranges;
   - [Availability/RoomAvailabilityEndpoint.cs](HotelManagement/Availability/RoomAvailabilityEndpoint.cs): the search,
     driven by a query plan;
   - [Availability/RoomAvailabilityNight.cs](HotelManagement/Availability/RoomAvailabilityNight.cs): the same data as a
     flat table, one row per room per night (`EventProjection`);
   - [Rooms/RoomInventoryProjection.cs](HotelManagement/Rooms/RoomInventoryProjection.cs),
     [Availability/AvailabilityHorizonProjection.cs](HotelManagement/Availability/AvailabilityHorizonProjection.cs):
     `SingleTagProjection`;
   - [Rooms/CleaningScheduleProjection.cs](HotelManagement/Rooms/CleaningScheduleProjection.cs),
     [Stays/GuestRosterProjection.cs](HotelManagement/Stays/GuestRosterProjection.cs): batch `IProjection`s;
   - [Bookings/BookingLookupProjection.cs](HotelManagement/Bookings/BookingLookupProjection.cs),
     [Folios/Folio.cs](HotelManagement/Folios/Folio.cs),
     [Folios/SalesReportProjection.cs](HotelManagement/Folios/SalesReportProjection.cs),
     [Availability/BookingWindowProjection.cs](HotelManagement/Availability/BookingWindowProjection.cs).
5. **Automations.** These handle events forwarded from Marten (`UseFastEventForwarding`) and issue commands:
   - [Availability/AvailabilityMaintainer.cs](HotelManagement/Availability/AvailabilityMaintainer.cs): declarative,
     batched reads;
   - [Stays/CheckOutAutomation.cs](HotelManagement/Stays/CheckOutAutomation.cs): a scheduled check per stay;
   - [Folios/FolioSettler.cs](HotelManagement/Folios/FolioSettler.cs);
   - [Folios/FolioMailer.cs](HotelManagement/Folios/FolioMailer.cs): tries again 15 minutes later.
6. **Translations** from raw JSON on Kafka:
   [Availability/ExtendBookingWindow.cs](HotelManagement/Availability/ExtendBookingWindow.cs) (`week-elapsed`) and
   [Stays/HotelProximityTranslator.cs](HotelManagement/Stays/HotelProximityTranslator.cs) (`position-updated`).
7. **Specs** in [HotelManagement.Specs](HotelManagement.Specs):
   - [TestSupport.cs](HotelManagement.Specs/TestSupport.cs): the shared Alba host, the base classes, and the gateway
     steps;
   - [Support/HotelVocabulary.cs](HotelManagement.Specs/Support/HotelVocabulary.cs): Given steps, one class per tag;
   - [Bookings/BookRoom.cs](HotelManagement.Specs/Bookings/BookRoom.cs): the source model's examples for one slice;
   - [Bookings/BookRoomEdgeCases.cs](HotelManagement.Specs/Bookings/BookRoomEdgeCases.cs): the boundary and the
     `OnCommitFailed` race;
   - `*DeliveryFailure.cs` and `*Contract.cs`: Kafka refusals, and the raw-JSON contracts.

## Where it came from

The domain is **Howard Dierking's hotel Event Model**, `blueprint_dsl_dcb`, from his
[mermaid-event-model](https://github.com/howarddierking/mermaid-event-model) project (MIT licensed): the
[model](https://github.com/howarddierking/mermaid-event-model/blob/main/blueprint_dsl_dcb.md) and its
[slices](https://github.com/howarddierking/mermaid-event-model/tree/main/blueprint_dsl_dcb-slices), each with
Given/When/Then examples. Howard also built a Java and AxonIQ implementation,
[hotelmgmt-java](https://github.com/howarddierking/hotelmgmt-java). This sample is an independent Wolverine and
Marten implementation, written from the model and its examples. It shares no code with the Java implementation.

It was built spec-first with the Critter Stack AI skills and `wolverine scaffold`. Every modeling and design
question went to a stakeholder, and [INTERVIEW-LOG.md](INTERVIEW-LOG.md) records the 33 answers. Code comments such as
"Jeremy, round 2" point into that log. The `TODO` comments mark the few choices made without asking. It replaces an earlier version of
this sample, whose `#region sample_hotel_*` markers no docs page pulled in. They are not carried over. The earlier
version used the `hotel_management` database. This one uses `hotel_management_dcb`, so the two schemas never meet.
