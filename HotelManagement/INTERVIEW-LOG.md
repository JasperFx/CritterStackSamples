# Interview log: HotelManagement take 2

Stakeholder and domain expert: Jeremy (Critter Stack maintainer). Interviewer: the rehearsal session.
Skill followed: `critterstack-sdd-event-model-from-conversation` (ai-skills main @ 43d879af0), plus the bootstrap skill's
questions (`critterstack-arch-new-project-wolverine-marten`).

Domain source: Howard Dierking's `blueprint_dsl_dcb` Event Model and its 21 slice files (MIT). Read from GitHub
2026-12-16; the slice tests were compacted for the interview, never code from the Java implementation or the existing
sample.

Each entry: the question as put, the options offered (recommended first), and Jeremy's answer.

## Round 1: ground rules and bootstrap

| # | Question | Offered | Jeremy's answer |
|---|---|---|---|
| 1 | Treat Howard's model as the trusted source, batch-confirm per chapter, Question only where silent or where #56/#60/#16 change it? | trusted + batch-confirm (rec.) / walk every slice / trim scope | **Trusted, batch-confirm** |
| 2 | Mutable or immutable documents (boundary models and read models)? | mutable (rec.) / immutable | **Mutable** → `[assembly: ScaffoldDocuments(ScaffoldDocuments.Mutable)]` |
| 3 | Event metadata: correlation and causation ids on every event? | correlation + causation (rec.) / off / all incl. user name | **Correlation + causation** |
| 4 | How do `Week Elapsed` (weekly clock) and `Position Updated` (phones) arrive? | Kafka raw JSON (rec.) / Kafka + HTTP stand-ins / HTTP only / clock internal | **Kafka, raw JSON** (non-Wolverine producers; contract tests with `WhenReceivedRaw`) |

## Round 2: the consistency boundaries

| # | Question | Offered | Jeremy's answer |
|---|---|---|---|
| 5 | How do the events carry the four DCB axes (email, roomNumber, bookingId, weekOf)? #16 wants a strong-typed `RoomNumber` | strong-typed tag types as `[DcbTag]` members (rec.) / plain members + `TagWith` rules / only RoomNumber strong-typed | **Strong-typed, `[DcbTag]`**: `GuestEmail`, `RoomNumber`, `BookingId`, `BookingWeek` |
| 6 | Streams: `BookingId` as a stream-identity tag (jasperfx#1419), Room a plain tag (an int tag can't key a stream), per #60 as revised 12/14? | #60 as revised (rec.) / pure DCB, no stream identity | **#60 as revised**: `BookingId.AsStreamIdentity()`, Folio a single-stream projection, `RoomNumber` a tag projected with `SingleTagProjection` |
| 7 | Book Room's card hold, with no async HTTP handler (#56 topic 7, #16) | Before step + `OnCommitFailed` (rec.) / `IEventBoundary` + explicit save | **Before step + `OnCommitFailed`**: the step calls Authorize Hold after the other refusals and answers card-declined; `Post` is a pure decider; `OnCommitFailed` voids the hold |
| 8 | Room Availability's grain (Howard: per room per night; #56 topic 4: one doc per room) | per-room doc + flat table (rec.) / per-room doc only / row per room per night | **Per-room document** (`SingleTagProjection<RoomAvailability, RoomNumber>`, night ranges, index on the dates) **plus a flat-table projection** as the tutorial's alternative |

## Round 3: the chapters, against Howard's model

| # | Question | Offered | Jeremy's answer |
|---|---|---|---|
| 9 | Guests + Rooms as written (Register, Add Room, View Room Inventory, Ready Room, View Cleaning Schedule; 19 examples)? | as written (rec.) / as written + room type compared without case everywhere | **As written.** Only `Any` is compared without case; other room types match exactly as Howard's examples show |
| 10 | Availability chapter as written; when does the Availability Maintainer look (Howard: whenever window or horizon changes; #56 item 9: not after every Availability Rolled)? | window extended + room added (rec.) / also on Availability Rolled | **Booking Window Extended** (every room behind the new window) **and Room Added** (that room, if there is a window). Availability Rolled triggers nothing |
| 11 | Bookings + Stays as written; how does the Check-out Automation get its "an hour after checkOutBy" moment? | timer per stay (rec.) / recurring sweep | **Timer per stay**: Check-in schedules Check Out Departed Guest for checkOutBy + 1 h; Guest Left Hotel issues one per row already past due; the command re-decides from events |
| 12 | Folios as written; what does a gateway **error** (timeout, 5xx), as opposed to a decline, do? | retry with the idempotency key (rec.) / error = settlement failed / Question | **Retry**: transient errors retry the message, the bookingId is the gateway's idempotency key (#56 item 5); only a decline records Folio Settlement Failed; exhausted retries go to the error queue |

## Round 4: what Howard leaves to the application

| # | Question | Offered | Jeremy's answer |
|---|---|---|---|
| 13 | HTTP status of refusals (Validate defaults to 400; #56 item 10: "already exists" is 409) | 409 exists + 400 rest (rec.) / 409 exists + 404 not-found + 400 rest | **409** for guest-already-registered and room-already-exists, **400** for every other refusal, not-found ones included |
| 14 | The hotel's time zone (Howard's tests take UTC) | configurable, default UTC (rec.) / fixed UTC / a named zone | **Configurable, default UTC**: `Hotel` settings hold the zone, checkout time 10:00, the 180 days and the grounds rectangle |
| 15 | Send Folio's "later pass" when the email gateway doesn't accept a message | reschedule in 15 min (rec.) / 1 hour / Question | **Reschedule that folio's mail 15 minutes later**, until sent |
| 16 | Book Room's response and the read-only GETs (#56 item 7, 12/14 topic 6) | 201 + Location `/api/folios/{id}` + `StreamOne`/`StreamMany` GETs (rec.) / no Location | **201 with the bookingId, Location `/api/folios/{bookingId}`; every read-only GET streams with `StreamOne`/`StreamMany`, synchronous** |

## Round 5: delivery guarantees and ordering, per cross-boundary message (pass 6)

| # | Message | Offered | Jeremy's answer |
|---|---|---|---|
| 17 | `Position Updated` (phones → Kafka, raw JSON) | FireAndForget + OrderedBy(Email) (rec.) / AtLeastOnce + OrderedBy(Email) / FireAndForget unordered | **FireAndForget, ordered per email**: a lost report is harmless, a duplicate changes nothing, one guest's reports in order |
| 18 | `Week Elapsed` (clock → Kafka, raw JSON) | AtLeastOnce (rec.) / FireAndForget / EffectivelyOnce | **AtLeastOnce**, unordered (an older week arriving late changes nothing) |
| 19 | `Settle Folio` (the payment gateway: capture + charge) | AtLeastOnce (rec.) / EffectivelyOnce / AtMostOnce | **AtLeastOnce**: the handler re-decides from events and the gateway de-dups on bookingId |
| 20 | The Folio Mailer's message (email gateway) and `Record Folio Sent` | both AtLeastOnce (rec.) / mail FireAndForget + record AtLeastOnce / both EffectivelyOnce | **Both AtLeastOnce** |

## Round 6: the remaining local messages, and each route's durability

| # | Question | Offered | Jeremy's answer |
|---|---|---|---|
| 21 | Guarantee for forwarded trigger events, `Roll Availability`, `Check Out Departed Guest`, and voiding Book Room's hold | all AtLeastOnce + void via a message (rec.) / all AtLeastOnce + void inline / forwarded events FireAndForget | **All AtLeastOnce; `OnCommitFailed` publishes a `Void Card Hold` message** (authorizationId is the gateway's key) |
| 22 | Durable local queues (route choice, never a default) | `UseDurableLocalQueues()` (rec.) / durable only for money + checkout queues | **`opts.Policies.UseDurableLocalQueues()`**: every local queue durable |
| 23 | The Kafka listeners | week-elapsed `ProcessInline()`, position-updated buffered + partitioned by email (rec.) / week-elapsed durable inbox / both durable inbox | **week-elapsed `.ProcessInline()`** (offset committed after handling, no inbox), **position-updated buffered, partitioned by email** |
| 24 | Any outbound broker route? (Howard's model publishes nothing; the gateways are request/reply) | no outbound route (rec.) / publish integration events | **Publish integration events** to Kafka (follow-up in round 7) |

## Round 7: outbound integration events, and concurrency (no blanket policy)

| # | Question | Offered | Jeremy's answer |
|---|---|---|---|
| 25 | Which facts do other systems hear about over Kafka? | Room Booked / Checked In + Checked Out / Folio Settled / Guest Registered (multi-select) | **All four groups**: Room Booked, Checked In, Checked Out, Folio Settled, Guest Registered |
| 26 | How do they go out? | separate integration contracts, raw JSON, a topic per contract, AtLeastOnce + durable outbox + OrderedBy(BookingId) (rec.) / FireAndForget buffered / AtLeastOnce unordered | **AtLeastOnce with `.UseDurableOutbox()` on those publishing rules only, ordered per booking** (Guest Registered has no booking: unordered) |
| 27 | A lost DCB race on the HTTP commands (Register, Add Room, Ready Room, Check-in, Check Out) | retry then 409, per endpoint (rec.) / 409 at once | **Retry, then 409**, declared per endpoint, not as a global policy |
| 28 | A lost race on Book Room, and on the message handlers | Book Room: void (OnCommitFailed) + 409 room-unavailable, no retry; messages: retry with cooldown then error queue, per handler (rec.) / Book Room void + retry once / no retries anywhere | **Book Room: no retry, void the hold, 409 with `room-unavailable`. Message handlers: retry with cooldown, then the error queue, declared on each handler** |

## Round 8: playback before scaffolding

`describe-event-model` read back: 6 chapters, 29 slices, 141 of Howard's examples on the model as specification
bodies (generated from his slice files by `tools/examples_to_csharp.py`), 19 messages declared, 0 hotspots, no open
Questions. The rules are Howard's sentences, grouped to at most five per slice (`tools/rules.json`).

| # | Question | Offered | Jeremy's answer |
|---|---|---|---|
| 29 | Proceed to `scaffold --pending-specs` with this model and these rules? | proceed (rec.) / change something first | **Proceed** |
| 30 | Book Room's refusals: Howard's order, answering with the first that fails only? | first failing only (rec.) / every failing refusal | **First failing only**, in Howard's order; card-declined last (the Before step runs after Validate) |

Left out on purpose: sign-in (Howard: "once a sign-in slice exists, the email will come from the signed-in guest"),
extra folio charges (minibar, room service), an extended checkout. Neighbouring systems: the payment and email
gateways (request/reply), the weekly clock and the phones (Kafka in), partner systems (Kafka out).

## Round 9: after the scaffold

| # | Question | Offered | Jeremy's answer |
|---|---|---|---|
| 31 | When Kafka refuses an outbound integration event (durable outbox, AtLeastOnce) | ConfigureSending: retry 3x, then pause the sender 30 s (rec.) / no rule, the outbox resends / retry 3x then dead-letter | **Retry 3 times, then pause that topic's sender**; the outbox keeps the message. A sending-failure spec per publishing slice |
| 32 | The scaffold's shared Given vocabulary is per aggregate (#6685), and this model has none. Write one by hand? | one per DCB tag (rec.) / one per chapter | **One per tag**: room, guest, booking, week |

## Round 10: after describe-event-model

| # | Question | Offered | Jeremy's answer |
|---|---|---|---|
| 33 | `Ordering of PositionUpdated`: the Kafka listener is partitioned by email, but the conventional local queue for the handled type processes in parallel. That route? | partition it too (rec.) / leave the hotspot / stop local routing | **Partition the local queue too** (the scaffold's line) |

## Not asked: implementation choices I made myself

Jeremy asked (through the supervisor) for the run to finish without stopping, so these are recorded as assumptions in
`REHEARSAL-REPORT.md` ("Assumptions for Jeremy's review"), each with a TODO in the code: midpoint rounding away from
zero; Async lifecycle for the screen-only views; the integration contracts' names, fields and topics; the wording and
grouping of Howard's rules. No delivery guarantee and no durable route was decided without him.

## Review comments

| # | Jeremy's comment | Done |
|---|---|---|
| R1 | `Program.cs` repeats `ByMessage<…V1>(x => x.BookingId.ToString())` per contract: use a marker interface and one rule | `IBookingMessage { Guid BookingId }` on the four booking-keyed contracts, and one `opts.MessagePartitioning.ByMessage<IBookingMessage>(…)`. Named for the booking, not the room: three of the four aren't about a room. `MessageGrouping<T>` matches with `envelope.Message is T`, so a new contract only implements the interface |
| R2 | The Availability Maintainer makes several database calls: batch them, declaratively with `[Entity]` and `[All]` where possible, explicitly through Marten otherwise. Then: make sure Wolverine batches the declarative reads, and if not, it's a 7.2 issue | The Maintainer is two pure functions: `[FirstOrDefault] BookingWindow?` (a singleton, no id on the event) with `[All] IReadOnlyList<AvailabilityHorizon>`, and `[FirstOrDefault]` with `[Entity(nameof(RoomAdded.RoomNumber))] AvailabilityHorizon?`. The CleaningSchedule and GuestRoster projections use an explicit `CreateBatchQuery()`. **Wolverine did not batch the declarative reads**: `FirstOrDefaultFrame` isn't an `IBatchableFrame`, so each handler has one batchable read and `MartenBatchingPolicy` skips it. Filed as JasperFx/wolverine#6729 (7.2). Jeremy kept the declarative code. The two folio handlers keep their single `LoadAsync`: `[Entity]` can't load a `Guid`-keyed Folio by the strong-typed `BookingId`, and its error misnames the cause (also #6729) |
