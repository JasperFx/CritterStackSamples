# HotelManagement

A hotel, end to end: guests register, the manager adds rooms, a rolling 180-day booking window seeds each room's
availability night by night, guests search and book (with an authorization hold on their card), check in, wander off
and come back (their phone says so), check out by themselves or get checked out once they have left, and each stay's
folio is settled with the payment gateway and emailed to the guest.

Every decision is a **Dynamic Consistency Boundary** (DCB) decision. There are no aggregates and no streams to
decide against: each command reads the events tagged with the room, the guest's email, the booking or the week it is
about, and its save fails if anything inside that boundary was appended after it read. Book Room, for example, reads
the room's history *and* the guest's registration, two boundaries no single stream holds.

The behaviour is specified by **157 Bobcat specifications**: one for every example in the Event Model (141), plus 16
edge cases the model doesn't show (each command's consistency boundary, concurrent writers, and the automations
heard through Marten's event forwarding).

## Where it came from

The domain is **Howard Dierking's hotel Event Model**, `blueprint_dsl_dcb`, from his
[mermaid-event-model](https://github.com/howarddierking/mermaid-event-model) project (MIT licensed):

- the model: [blueprint_dsl_dcb.md](https://github.com/howarddierking/mermaid-event-model/blob/main/blueprint_dsl_dcb.md),
  and [in the model viewer](https://howarddierking.github.io/mermaid-event-model/model-viewer.html?model=blueprint_dsl_dcb);
- its slices, each with a description and Given/When/Then tests:
  [blueprint_dsl_dcb-slices](https://github.com/howarddierking/mermaid-event-model/tree/main/blueprint_dsl_dcb-slices).

Howard also built a Java and AxonIQ 5 implementation of the same model,
[hotelmgmt-java](https://github.com/howarddierking/hotelmgmt-java). **This sample is an independent Wolverine and
Marten implementation of the same Event Model.** It was written from the model and its slice tests, not from the Java
code, and shares no code or text with it.

The spec class for each slice names the slice it comes from (`// slice: book_room`), and each specification is named
for the model's example (`refuses_a_stay_that_ends_more_than_180_days_out` is the example *Refuses a stay that ends
more than 180 days out*), so the two can be read side by side.

It was built with the Critter Stack AI skills, spec-first: the model declared in C#, specifications written from its
examples and seen red, then the implementation. [SKILLS-NOTES.md](SKILLS-NOTES.md) records where a skill or a tool
helped, was wrong, or was out of date with the packages.

It goes with these docs:

- Marten, [Dynamic Consistency Boundary](https://martendb.io/events/dcb): tag types, tag rules, tag queries,
  `IdentityFromTag`;
- Wolverine, [Dynamic Consistency Boundary (DCB)](https://wolverinefx.net/guide/durability/marten/event-sourcing.html#dynamic-consistency-boundary-dcb),
  for `[DcbModel]` and `Load()` returning an `EventTagQuery`;
- Wolverine, [Specifications with Bobcat](https://wolverinefx.net/guide/testing-with-bobcat.html).

## The model in code

| Chapter | Slice | In code |
|---------|-------|---------|
| Guests | Register | `POST /api/guests`, decides by email |
| Rooms | Add Room | `POST /api/rooms`, decides by room number |
| | View Room Inventory | `RoomInventoryProjection`, `GET /api/rooms` |
| | Ready Room | `POST /api/rooms/ready`, decides by room number |
| | View Cleaning Schedule | `CleaningScheduleProjection`, `GET /api/cleaning-schedule` |
| Availability | Extend Booking Window | `WeekElapsed` translated to `ExtendBookingWindow`, decides by week |
| | Track Booking Window | `BookingWindowProjection`, `GET /api/booking-window` |
| | Track Availability Horizon | `AvailabilityHorizonProjection` |
| | Roll Availability | the Availability Maintainer (`MaintainAvailability`) and `RollAvailability`, decides by room number |
| | View Room Availability | `RoomAvailabilityProjection`, `GET /api/availability` |
| Bookings | Book Room | `POST /api/bookings`, decides by room number **and** email, calls the payment gateway |
| | View Booking Lookup | `BookingLookupProjection`, `GET /api/bookings/{bookingId}/room` |
| Stays | Check-in | `POST /api/check-ins`, decides by booking, email **and** room number |
| | Check Out | `POST /api/check-outs`, decides by booking |
| | Hotel Proximity Translator | `PositionUpdated` handler, decides by email |
| | Track Guest Presence | `GuestRosterProjection`, `GET /api/guest-roster` |
| | Check-out Automation | `ReviewGuestRosterRow` (a timer set at check-in, and on every departure) and `CheckOutDepartedGuest`, decides by booking and email |
| Folios | Track Folio | `FolioProjection` (grouped by the booking tag), `GET /api/folios/{bookingId}` |
| | Settle Folio | the Folio Settler (`ReviewFolioForSettlement`) and `SettleFolio`, decides by booking, calls the payment gateway |
| | Send Folio | the Folio Mailer (`ReviewFolioForMailing`), the email gateway, and `RecordFolioSent`, decides by booking |
| | View Sales Report | `SalesReportProjection`, `GET /api/sales-report` |

The four tags are `GuestEmail`, `RoomNumber`, `BookingId` and `BookingWeek` ([Tags.cs](HotelManagement/Tags.cs)).
The events keep plain values (an `int` room number, a `string` email), and typed tag rules in
[Program.cs](HotelManagement/Program.cs) say which values are tags.

## Packages

| Package | Version |
|---------|---------|
| WolverineFx.Http.Marten (brings WolverineFx, WolverineFx.Marten, Marten 10.0.0-rc.6, JasperFx 3.23.0) | 7.0.0-rc.9 |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.9 |
| WolverineFx.Bobcat.Http (specs) | 7.0.0-rc.9 |
| Bobcat, Bobcat.Xunit, Bobcat.Generators (specs) | 1.3.5 |
| Alba (specs) | 9.0.0 |
| xunit.v3 (specs) | 4.0.4 |

Versions live in [Directory.Build.props](Directory.Build.props).

## Running it

PostgreSQL from the repository's [docker-compose.yml](../docker-compose.yml), on port 5433. The application creates
its own `hotel_management` database and its schema on startup.

```bash
docker compose up -d          # from the repository root
cd HotelManagement/HotelManagement
dotnet run                    # http://localhost:5312
```

Then walk a stay through it. The weekly clock and the guests' phones are outside the domain; two endpoints stand in
for them ([OutsideWorld.cs](HotelManagement/Infrastructure/OutsideWorld.cs)).

```bash
B=http://localhost:5312
IN=$(date -u -v+7d +%F); OUT=$(date -u -v+9d +%F)   # GNU date: date -u -d '+7 days' +%F

# The weekly clock ticks: the booking window runs 180 days past this week's Monday
curl -X POST $B/api/outside/week-elapsed -H 'content-type: application/json' -d "{\"occurredAt\":\"$(date -u +%F)\"}"

# A room, and a guest. Room Added is forwarded to the Availability Maintainer, which rolls the room's nights
curl -X POST $B/api/rooms -H 'content-type: application/json' \
  -d '{"roomNumber":101,"floor":1,"roomType":"Double","capacity":2,"nightlyRate":180.00}'
curl -X POST $B/api/guests -H 'content-type: application/json' \
  -d '{"name":"Ada Lovelace","email":"ada@example.com","password":"secret"}'

# Search, then book: 2 nights at 180.00, with 270.00 held on the card
curl "$B/api/availability?roomType=Any&capacity=2&checkIn=$IN&checkOut=$OUT"
curl -X POST $B/api/bookings -H 'content-type: application/json' \
  -d "{\"email\":\"ada@example.com\",\"roomNumber\":101,\"checkIn\":\"$IN\",\"checkOut\":\"$OUT\",\"cardToken\":\"tok-visa-4242\"}"

# The booking's folio, and the cleaning job it scheduled
curl $B/api/folios/<bookingId>
curl $B/api/cleaning-schedule
```

Checking in opens on the first night of the stay, so `POST /api/check-ins` answers `too-early-to-check-in` until
then: the specifications are where the rest of the stay plays out, with the clock frozen. The payment and email
gateways are a sandbox that approves everything and an email written to the log.

## Testing it

```bash
cd HotelManagement
dotnet test --solution HotelManagement.slnx
```

157 specifications, on the application's own database. They run one at a time; each starts from an empty store.

- **Commands over HTTP** (`WolverineHttpSpec`): Given the hotel's history as events, When the command is posted,
  Then the event appended (`ThenEvents`), or the refusal (`ThenRefusedWithProblem` with the model's sentence as the
  ProblemDetails `Detail`, and `ThenNoEvents`).
- **Commands from automations** (`WhenReceived`): the same, with a refusal thrown (`ThenRefusedWith`), and the
  model's "nothing is emitted and nothing fails" as `ThenTheActSucceeded` plus `ThenNoEvents`.
- **Automations**: the model gives each automation's todo-list rows; the specifications arrange the events those
  rows are projected from, act on the automation's look at its list, and check the command it issues
  (`ThenMessageSent`) and, because that command runs too, the event it causes (`ThenCaused`).
- **Read models**: `ThenReadModel`, `ThenDocuments` and `ThenNoReadModel` after the events, and the screens' queries
  with `WhenReading`.
- **DCB**: `ThenTheConsistencyBoundaryIs` for each command's tag query, `ThenAConcurrentEventWouldConflict` /
  `WouldNotConflict`, and `WhileActing(concurrently: ...)` for a real concurrent writer: a registration that loses
  the race is a 409, and a booking that loses it is refused and its card hold voided.
- **The gateways** are scripted per specification (`GivenThePaymentGatewayApprovesTheHold("auth-001")`), and a
  specification with no reply says the gateway was never asked (`ThenNoHoldWasRequested`).
- **The clock**: `GivenToday` and `GivenNow` freeze "today" and "now" for the decisions. See
  [SpecClock.cs](HotelManagement.Specs/Support/SpecClock.cs) for why these, and not Bobcat's `ShareClock()`.

## Walkthrough

1. [Guests/GuestsModel.cs](HotelManagement/Guests/GuestsModel.cs) and its four siblings: the Event Model declared in
   C# with `EventModelBuilder`, slice by slice: actors, screens, what each command reads by tag, what it emits and
   how it refuses. `dotnet run -- describe-event-model` prints it merged with what the code derives.
2. [Guests/Register.cs](HotelManagement/Guests/Register.cs): the smallest DCB decision. `Load()` returns the tag
   query, `[BoundaryAggregate]` folds it, `Validate` refuses, `Post` returns the event.
3. [Bookings/BookRoom.cs](HotelManagement/Bookings/BookRoom.cs): a decision over two boundaries, six refusals in the
   model's order, then the payment gateway, and a save the endpoint makes itself so it can void the hold when the
   room is taken in the meantime.
4. [Stays/CheckIn.cs](HotelManagement/Stays/CheckIn.cs): three boundaries, and one answer for three different
   mistakes, so nobody learns that a booking exists without knowing its email.
5. [Availability/RoomAvailability.cs](HotelManagement/Availability/RoomAvailability.cs): the read model keyed by a
   night no event carries, and the query rule ("count the free nights, compare with the nights asked for") that makes
   the booking window hold.
6. [Stays/CheckOutAutomation.cs](HotelManagement/Stays/CheckOutAutomation.cs) and
   [Folios/SettleFolio.cs](HotelManagement/Folios/SettleFolio.cs): automations that hear about events through
   Marten's event forwarding, look at their todo list, and issue the commands that decide from events.
7. [HotelManagement.Specs/Bookings/BookRoom.cs](HotelManagement.Specs/Bookings/BookRoom.cs): the Book Room
   examples as Bobcat specifications.
