# Notes on the AI skills, from building this sample

This sample was built with the Critter Stack AI skills, spec-first, against WolverineFx 7.0.0-rc.9, Marten
10.0.0-rc.6, JasperFx 3.23.0 and Bobcat 1.3.5. These are the places where a skill was wrong, missing something, or
out of date with those packages, for the ai-skills review. Each note says what the skill said and what was true.

The loop itself held up: declare the model, scaffold, write the specifications, see them red, implement until green,
check `describe-event-model` for drift. It took the model from nothing to 157 green specifications, with two
hotspots left (both on the stand-in endpoints for the outside feeds, explained below).

## critterstack-sdd-event-model-import

- **The import doesn't read this model's format, and the skill can't tell you that up front.** Howard Dierking's
  model is a mermaid `eventModel` block (`blueprint_dsl_dcb.md`, with `sliceTests` per slice). The skill lists four
  inputs (emlang, EM Spec JSON, dcb.events, ESDM). `critterstack import-event-model blueprint_dsl_dcb.md` said so
  clearly ("not an emlang file ..."), and the skill's "declare the model by hand" fallback worked. The mermaid
  `eventModel` / `sliceTests` grammar carries typed fields, `reads [...] by <tag>` clauses, error codes and
  Given/When/Then examples with values, so it would be a rich fifth input.
- **The import complained about port 5525 before reading the file**: "http://localhost:5525 is taken: another
  critterstack server ... so it did not start". A file-only import shouldn't need the server.
- **`references/declaring-the-model.md` is missing the DCB and board verbs** that JasperFx 3.23's
  `EventModelSliceBuilder` has and that a hand-declared DCB model needs: `Decides<TModel>()` with
  `ByTag<TTag>(commandMember)`, `.Emits<T>().TaggedBy<TTag>()`, `Refuses(...)`, `Rule(...)`, `Actor(...)`,
  `FromScreen(...)`, `Describe(...)`, `.On<T>().External(system)`, `Every`/`OnCron`. Its "Roles" table stops at
  `DeciderModel<T>()`. I found the rest in the JasperFx.Events XML docs. The main skill describes what an *import*
  writes for DCB (`.Reads<T>().By(...)`), but not how to write it by hand.

## critterstack-sdd-code-from-specs (and `references/wolverine-scaffold.md`)

`wolverine scaffold` over the hand-declared DCB model:

- **Bug: the DCB HTTP skeleton puts the route on `Load`.** It wrote `[WolverinePost("/api/register")]` and
  `[EmptyResponse]` above `public static EventTagQuery Load(...)` instead of above `Post`. Wolverine then compiled
  `Load` as the endpoint *and* as the load step, and every request answered 500 with
  `CS0128: A local variable or function named 'eventTagQuery' is already defined in this scope`. So every
  specification was red for the wrong reason until I moved the attributes by hand.
- **Bug: automation skeletons load the todo list with `[Entity]` and no resolvable id.** For
  `Automation("Availability Maintainer").On<RoomAdded>().Reads<BookingWindow>().Reads<AvailabilityHorizon>()` it
  wrote `Handle(RoomAdded roomAdded, [Entity] BookingWindow bookingWindow, [Entity] AvailabilityHorizon ...)`.
  Nothing on the event identifies either document, so the host failed to start:
  `InvalidEntityLoadUsageException: Unable to determine a value to load an entity of type BookingWindow`. Bobcat's
  `HandlerWarmUpException` named it clearly, but it made every specification red until fixed. An automation's todo
  list is a query over a read model, not a load by id.
- **`Load` stays a TODO even when the declaration names the member.** For
  `.Decides<AddRoomDecision>().ByTag<RoomNumber>(nameof(AddRoom.RoomNumber))` it warned "AddRoom has no strong-typed
  id member to tag the query with, so its Load method is a TODO". The declaration says which member supplies the
  tag. The DCB skill recommends plain event members and tag rules, so commands with no strong-typed members are the
  normal case for that style.
- **Wrong registration advice for `[BoundaryAggregate]`.** The scaffold said "register ... BookingDecision as a live
  single-stream aggregation, so [DcbModel] can fetch it by tags". `marten-advanced-dynamic-consistency-boundary`
  says not to add `LiveStreamAggregation<T>()` for a boundary aggregate, and nothing needed it. It also said to
  register the tag types, which were already registered.
- **The decider gets `Apply` methods only for the events it emits** (`Apply(RoomBooked)` on `BookingDecision`), not
  for the events it reads (`RoomAdded`, `Registered`, `CheckedOut`), which are most of the decision.
- **Query slices ignored the declared route.** `Query<RoomAvailability>("GET /api/availability")` came out as
  `GETApiAvailabilityEndpoint` at `/api/room-availability/{id}` with an `[Entity]` load, in
  `Features/Availability/GETApiAvailability.cs`. Every other skeleton went into the file that declares the command.
  The reference says the scaffold uses "the slice's route".
- **Every view got "register as `Snapshot<T>(SnapshotLifecycle.Async)`"**, which is a single-stream projection. In a
  DCB model nothing belongs to a stream, so every read model here is multi-stream (keyed by an event member, or by
  `IdentityFromTag`) or a batch `IProjection`.
- **The Availability Maintainer's handler went into `Rooms/AddRoom.cs`** (the file that declares `RoomAdded`), in
  another chapter from the slice. Translation slices are not scaffolded, and the reference's table doesn't say so
  (the run output does).
- **Wolverine guesses the slice pattern inconsistently.** It derived four message-handler commands
  (`ExtendBookingWindow`, `SettleFolio`, `RecordFolioSent`, `CheckOutDepartedGuest`) as Automation and one
  (`RollAvailability`) as Command. Each disagreed with its declaration until I added `[SlicePattern(SlicePattern.Command)]`.
  The skill only says "a message handler's pattern is often ambiguous".
- **`[SlicePattern]` on a Wolverine.HTTP endpoint method is ignored.** The two stand-in endpoints for the outside
  feeds (`POST /api/outside/week-elapsed` takes a `WeekElapsed`) merge with the translation slices that handle those
  messages, and Wolverine.HTTP claims Command against the handler's Translation. Putting
  `[SlicePattern(SlicePattern.Translation)]` on the endpoint method changed nothing, though Wolverine's XML docs say
  the pattern is read "on the chain's handler method, else on its handler type". These are the only two hotspots
  `describe-event-model --hotspots-only` reports for the sample.
- **`describe-event-model`'s `boundary query:` is wrong for handlers that take `[DcbModel] IEventBoundary<T>`.** For
  Book Room it printed `roomNumber: RoomBooked; guestEmail: (no event types)`, and for Settle Folio only its two
  emitted events. With a plain `[DcbModel] T` parameter it lists every event the model folds, as the skill
  describes. It looks like the `IEventBoundary<T>` form falls back to the slice's emitted events. The skill also
  doesn't say that the derived query is coarser than a `Load()` that narrows each tag with `AndEventsOfType`. The
  specs' `ThenTheConsistencyBoundaryIs` checks the narrowed query, so the two disagree legitimately.
- **Views report `handled by: nothing yet`** in `describe-event-model` for every registered projection, whether it
  is a `MultiStreamProjection` or an `IProjection`.

## critterstack-sdd-bobcat-authoring

- **The version guidance is out of date.** The skill says "Versions this skill describes: Bobcat 1.0.0 and
  WolverineFx.Bobcat 6.56.0", "Bobcat 1.x stays on JasperFx 2.x" and "Pair Bobcat 1.x with WolverineFx 6.x". In
  fact WolverineFx.Bobcat 7.0.0-rc.9 depends on Bobcat 1.3.5, on JasperFx 3.23.0. The csproj template pins
  WolverineFx.Bobcat 6.56.0 and xunit.v3 4.0.2.
- **The clock doesn't reach the application.** The vocabulary says `GivenTheDateIs` / `GivenTheTimeIs` "freeze
  the ambient clock (`BobcatClock.Current`)", and says nothing about how the app gets it. Bobcat has
  `services.ShareClock()`, which is in Bobcat.dll but not in the XML docs; Wolverine.Bobcat's `WhenTimePasses`
  docs mention it. `ShareClock()` registers a TimeProvider over the `AsyncLocal` ambient clock. Handlers run by
  Alba's TestServer and by Wolverine's local queues don't carry the specification's execution context, so every
  decision saw the real time (Check-in answered `stay-ended` for a stay in 2026-09). Bobcat's own XML says "Full
  Alba/host wiring tracks JasperFx/alba#230". The sample works around it with a fixture-level `SpecClock` and two
  `[Given]` steps (see `HotelManagement.Specs/Support/SpecClock.cs`). The skill should say how to share the clock,
  and that today `ShareClock()` doesn't reach a Wolverine or Alba handler.
- **`ThenMatches` can't compare a top-level collection.** The skill presents `Expect.InAnyOrder(...)` /
  `Expect.Exactly(...)` and "a bare collection already means exactly these, in any order". At the top level,
  `ThenMatches(list, Expect.InAnyOrder(...))` failed with `[0] expected ExpectedItems but was List<RoomInventory>`,
  and a bare `object[]` with `[0] expected object[] but was List<...>`. The `Expect.*` forms only work as a member
  expectation. The sample's list endpoints therefore return a small response record (`AvailableRooms(Nights)`) so
  the specs can use `Specify<AvailableRooms>().With(x => x.Nights, Expect.InAnyOrder(...))`. The skill should say
  that, or `ThenMatches` should handle a collection subject.
- **`Tagged(Specify<T>()..., tags)` throws.** The vocabulary table lists both `Tagged(event, tags…)` and
  `Specify<T>().Tagged(tags…)`. Passing a partial to the first is `ArgumentException: A partial CheckedOut names
  its tags itself: Specify<CheckedOut>().Tagged(...)`. Fine as a rule, but worth a line.
- **An exception discarded by an error policy is invisible to `ThenRefusedWith`.** With
  `opts.OnException<RefusalException>().Discard()`, a handler that threw the refusal read as "Expected the act to be
  refused with "...", but it succeeded". Removing the policy fixed it. Neither the authoring skill nor
  `wolverine-messaging-resiliency-policies` warns that a discard hides the refusal from a tracked session.
- **There is no "nothing was appended, cascades included" step.** `ThenNoEvents()` judges only the act's own events.
  The model's automation and translation examples often say "then: nothing" about a cascade, so the sample adds a
  `[Then("nothing is appended")]` step over `LastAct.AllNewEvents`.
- What worked well: gathered failures (one run reported every wrong step); `HandlerWarmUpException` naming the
  handler that wouldn't compile; the DCB steps (`ThenTheConsistencyBoundaryIs`,
  `ThenAConcurrentEventWouldConflict`, `WhileActing(concurrently:)`); scripting request/reply gateways with
  `[Given]`/`[Then]` step methods on the base class.

## critterstack-sdd-specs-from-model

- **A `context` read model as `GivenReadModel` breaks for automations whose command runs in the same act.** The
  mapping table says a given read model becomes `GivenReadModel<T>(...)`. This model's automation examples give
  only todo-list rows ("Folio at Checked out, then Settle Folio is issued"). With `GivenReadModel` the issued
  command runs in the same tracked session against an empty history and refuses (`not-checked-out`), which fails
  the act. The sample arranges the events the rows are projected from instead, then checks `ThenMessageSent` and
  `ThenCaused`. The skill should mention this case.
- The hand-written route ("no tool writes specs from a hand-declared model") was right, and the naming advice
  (method named for the example, `[BobcatFeature]` named for the slice) kept 141 specifications traceable to the
  model.

## marten-advanced-dynamic-consistency-boundary

- **A `[DcbModel]` handler returning a nullable single event appends `null`.** The skill says return values "follow
  the `[AggregateHandler]` conventions", where a `TEvent?` return of null appends nothing (the scaffold even writes
  "or null when there is nothing to record"). For a DCB handler the generated code is
  `eventBoundaryOfFolioSentDecision.AppendOne(outgoing1);` with no null guard, which throws
  `ArgumentNullException (Parameter '@event')`. The sample returns `IEnumerable<object>` from every DCB handler
  that may append nothing.
- **HTTP endpoints answer 409 for a `DcbConcurrencyException`** with no setup (a registration that loses the race
  is a 409). The skill only describes the message-handler retry policy, and `wolverine-http-marten-integration`
  lists `ConcurrencyException`, `StreamLockedException` and others as 409s but not `DcbConcurrencyException`.
- **No guidance on read models in an all-DCB model.** No event belongs to a stream, so every read model is
  multi-stream. `IdentityFromTag<BookingId>()` worked well for the Folio. A read model whose events name a group
  rather than a row (Room Readied cleans every job of a room; Guest Left Hotel updates every booking of a guest) is
  harder: an Inline `EventProjection` that `LoadAsync`s a document created earlier in the same batch doesn't see it
  under lightweight sessions, and a specification's given history is one batch. The sample uses `IProjection` with a
  batch `ApplyAsync` for those three read models. `marten-projections-multi-stream` covers fan-out by an id list on
  the event, not by a lookup.
- The rest held up: `[BoundaryAggregate]` with `Apply` methods, typed `TagWith<TEvent, TTag>` (on `opts.Events`
  directly in Marten 10.0.0-rc.6), `Load()` returning an `EventTagQuery` with `AndEventsOfType` per tag, and a
  null boundary aggregate when nothing matched (the happy path for Register and Add Room).

## wolverine-http-marten-integration

- Everything in it is aggregate-shaped (`[Aggregate]`, `[WriteAggregate]`, `[ReadAggregate]`). There is nothing on
  `[DcbModel]` endpoints: `Load()` plus `Validate(... TModel? ...)` plus `Post(..., [DcbModel] TModel)`, or taking
  `IEventBoundary<T>` and saving explicitly when a request/reply call decides the answer (Book Room voids the card
  hold when its save loses the race).

## marten-aggregate-handler-workflow, and the code-generation pointers in several skills

- **`codegen-preview --handler` takes the message type, not the handler type.** The skills show
  `wolverine-diagnostics codegen-preview --handler "MyApp.Orders.ShipOrderHandler"`. In practice
  `--handler "HotelManagement.Folios.RecordFolioSentHandler"` answered "No handler found" and listed message types;
  `--handler "HotelManagement.Folios.RecordFolioSent"` worked.
- Handler discovery by name: classes named for the model's automations (`FolioSettler`, `FolioMailer`) were not
  found (`IndeterminateRoutesException`) until marked `[WolverineHandler]`. The handler-discovery convention (a type
  name ending in `Handler` or `Consumer`) is worth a line wherever a skill shows an automation handler.
- A `Load`/`LoadAsync` method on a handler class applies to every `Handle` in the class, so a class with
  `LoadAsync(GuestLeftHotel ...)` broke its `Handle(ReviewGuestRosterRow ...)` with `UnResolvableVariableException`.
  Easy to trip on when one automation class handles its trigger events and its own pass message.

## critterstack-arch-new-project-wolverine-marten

- The bootstrap uses `ConnectionStrings:Marten` and `connectionString.Replace("Database=myapp", "Database=postgres")`.
  This repository's `SAMPLE-STANDARD.md` uses `ConnectionStrings:postgres`, and `NpgsqlConnectionStringBuilder` is
  sturdier than a string replace. It also recommends `UseMandatoryStreamTypeDeclaration = true`, which doesn't fit a
  DCB-first model where nothing is appended to a typed stream. The skill doesn't mention DCB at all.

## wolverine-testing-alba

Not needed beyond what `WolverineHttpSpec` already wraps. `x.UseSetting("Logging:LogLevel:Default", "Warning")` on
the Alba builder kept the test output readable.
