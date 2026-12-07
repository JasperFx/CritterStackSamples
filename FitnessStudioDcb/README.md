# FitnessStudioDcb

A fitness studio where members book spots in classes. A booking has to respect two rules at once: the class
can't go over its capacity, and a member can't hold more bookings than their membership allows, across every class.
No single stream holds both, so the booking decides over a **Dynamic Consistency Boundary** (DCB): the events tagged
with the class OR the member, wherever they were appended. The decision fails to save if anything inside that boundary
was appended after it read, and Wolverine retries the decision or answers 409.

The same tags drive a projection: one `MemberActivity` document per member, grouped by the member tag with
`IdentityFromTag`.

It goes with these docs:

- Wolverine, [Dynamic Consistency Boundary (DCB)](https://wolverinefx.net/guide/durability/marten/event-sourcing.html#dynamic-consistency-boundary-dcb)
  and its [Implied Tags](https://wolverinefx.net/guide/durability/marten/event-sourcing.html#implied-tags) section;
- Marten, [Dynamic Consistency Boundary](https://martendb.io/events/dcb), for tag types, tag rules, `[DcbTag]`, tag
  queries, `IdentityFromTag` and what the concurrency check covers;
- Wolverine, [Testing with Bobcat](https://wolverinefx.net/guide/testing-with-bobcat.html#dynamic-consistency-boundaries)
  for the DCB specification steps.

## The domain

| Event | Stream | Tags, and where each one comes from |
|-------|--------|-------------------------------------|
| `ClassScheduled` | the class's | the class, from its `[DcbTag]` member |
| `MemberJoined` | the member's | the member, from an untyped tag rule, `TagWith<MemberJoined>` |
| `SpotBooked` | its own | the class from its `[DcbTag]` member, the member from a typed tag rule, `TagWith<SpotBooked, MemberId>` |
| `ClassCancelled` | the class's | the class from its `[DcbTag]` member, and every member booked into the class from an explicit `WithTag()` |

Three decisions:

- **`BookSpot`** (HTTP, `POST /api/bookings`) reads the class's events and the member's events, refuses with a
  ProblemDetails when the class is unknown, cancelled, full or already booked by the member, or when the member is at
  their limit, and otherwise appends a `SpotBooked`. A booking or a cancellation that commits inside the boundary
  while it decides is a **409 Conflict**.
- **`CancelClass`** (a message handler, triggered by `POST /api/classes/{classId}/cancellation`) reads the class's
  events and appends a `ClassCancelled` tagged with every member booked into it. No tag rule could do that, because
  the event's data doesn't say who was booked; only the decision does. Tagged with the members, the cancellation
  lands inside each member's own booking boundary, which hands their booking back, and on each member's activity
  document. A booking that commits while it decides makes the save fail, and the **retry policy** runs the decision
  again, which then tags the late booker too.
- **`ScheduleClass`** and **`JoinStudio`** (HTTP) start a stream each, with no tags named anywhere.

## Packages

| Package | Version |
|---------|---------|
| WolverineFx.Http.Marten (brings WolverineFx, WolverineFx.Marten, Marten 10.0.0-rc.5) | 7.0.0-rc.7 |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.7 |
| JasperFx, JasperFx.Events, JasperFx.SourceGenerator | 3.22.0 |
| WolverineFx.Bobcat.Http (tests) | 7.0.0-rc.7 |
| Bobcat, Bobcat.Xunit, Bobcat.Generators (tests) | 1.3.3 |
| Alba (tests) | 9.0.0 |
| xunit.v3 (tests) | 4.0.4 |

Versions live in [Directory.Build.props](Directory.Build.props). JasperFx is pinned above the 3.21.2 that Wolverine
and Marten bring, and the source generator with it, which writes the evolvers for the `[BoundaryAggregate]` types.

## Running it

PostgreSQL from the repository's [docker-compose.yml](../docker-compose.yml):

```bash
docker compose up -d
dotnet run --project FitnessStudioDcb
```

The service creates the `fitness_studio_dcb` database and its schema (`fitness_studio`) on startup, with a tag table
per tag type (`mt_event_tag_studio_class`, `mt_event_tag_member`), and listens on `http://localhost:5311`:

```bash
# A class with one spot, and two members: 201s, each with the new id
curl -s -X POST http://localhost:5311/api/classes -H 'content-type: application/json' -d '{"title":"Spin","capacity":1}'
curl -s -X POST http://localhost:5311/api/members -H 'content-type: application/json' -d '{"name":"Ada","maxActiveBookings":2}'
curl -s -X POST http://localhost:5311/api/members -H 'content-type: application/json' -d '{"name":"Grace","maxActiveBookings":2}'

# Ada books the spot: 204. Grace is refused: 400, "The class is full"
curl -s -X POST http://localhost:5311/api/bookings -H 'content-type: application/json' -d '{"classId":"<class>","memberId":"<ada>"}'
curl -s -X POST http://localhost:5311/api/bookings -H 'content-type: application/json' -d '{"classId":"<class>","memberId":"<grace>"}'

# Cancel the class: 202, and the CancelClass message is handled
curl -s -X POST http://localhost:5311/api/classes/<class>/cancellation -H 'content-type: application/json' -d '{"reason":"Instructor sick"}'

# The class folded from its tagged events (AggregateByTagsAsync)
curl -s http://localhost:5311/api/classes/<class>/roster

# Ada's MemberActivity document: spotsBooked 1, activeBookings 0, classesCancelled 1
curl -s http://localhost:5311/api/members/<ada>

# Every event tagged with Ada, from three streams (QueryByTagsAsync). The class_cancelled is there because the
# handler tagged it with her
curl -s http://localhost:5311/api/members/<ada>/timeline
```

## Testing it

```bash
dotnet test --solution FitnessStudioDcb.slnx
```

22 tests against the same PostgreSQL database, every one with classes and members of its own:

- [booking_a_spot.cs](FitnessStudioDcb.Tests/booking_a_spot.cs): Bobcat specifications of the booking endpoint. The
  booked event's tags (`ThenEvents(Specify<SpotBooked>().Tagged(theClass, theMember))`), the event found by the
  member's tag alone (`ThenEventsOn(EventTagQuery, ...)`), the boundary the endpoint loaded
  (`ThenTheConsistencyBoundaryIs`), what a concurrent append would have conflicted with
  (`ThenAConcurrentEventWouldConflict`), every refusal, a cancellation arranged with an explicit tag
  (`Tagged(new ClassCancelled(...), yoga, theMember)`), and a real concurrent booking with `WhileActing` that makes
  the endpoint answer 409.
- [cancelling_a_class.cs](FitnessStudioDcb.Tests/cancelling_a_class.cs): the cancellation tagged with every booked
  member, and a concurrent booking that the retry policy picks up (`ThenRetried()`) and tags too.
- [members_and_classes.cs](FitnessStudioDcb.Tests/members_and_classes.cs): the tags the store adds when a class is
  scheduled and a member joins, and the `MemberActivity` read model after a cancellation (`ThenReadModel`).
- [tag_queries_and_rebuilds.cs](FitnessStudioDcb.Tests/tag_queries_and_rebuilds.cs): plain tests of the read side.
  `QueryByTagsAsync(..., includeTags: true)` shows each event with every tag it was stored with, the timeline and
  roster endpoints through Alba, and a rebuild of `MemberActivityProjection` by the async daemon that ends with the
  same documents the inline projection wrote.

Every spec arranges its events through the store with `GivenEvents`, with no `Tagged(...)`, except for the one
cancellation that the handler would have tagged by hand: the store adds the `[DcbTag]` and tag-rule tags, just as it
does for the application.

## Walkthrough

1. [Tags.cs](FitnessStudioDcb/Tags.cs): the two tag types, `ClassId` and `MemberId`, strong-typed identifiers
   wrapping a `Guid`.
2. [Events.cs](FitnessStudioDcb/Events.cs): the four events, and which tag comes from where.
3. [Program.cs](FitnessStudioDcb/Program.cs): `RegisterTagType` for both tag types, the typed and the untyped tag
   rules, the `MemberActivityProjection`, and `OnException<DcbConcurrencyException>().RetryTimes(3)`.
4. [Bookings/BookSpot.cs](FitnessStudioDcb/Bookings/BookSpot.cs): the heart of it. `BookingDecision` is a
   `[BoundaryAggregate]`, `Load()` returns the `EventTagQuery` that is the boundary, `Validate()` refuses over the
   same boundary, and the endpoint takes the decision as a `[DcbModel]` parameter and returns the event.
5. [Classes/CancelClass.cs](FitnessStudioDcb/Classes/CancelClass.cs): a message handler that takes the
   `IEventBoundary<ClassRoster>` itself, to append a `ClassCancelled` built and tagged by hand with `WithTag()`.
6. [Classes/ClassRoster.cs](FitnessStudioDcb/Classes/ClassRoster.cs) and
   [Classes/GetClassRoster.cs](FitnessStudioDcb/Classes/GetClassRoster.cs): another boundary aggregate, read with
   `AggregateByTagsAsync` from a query session.
7. [Members/MemberActivity.cs](FitnessStudioDcb/Members/MemberActivity.cs): a multi-stream projection grouped by
   `IdentityFromTag<MemberId>()`.
8. [Members/GetMember.cs](FitnessStudioDcb/Members/GetMember.cs): the `MemberActivity` document by `[Entity]`, and
   the member's timeline from `QueryByTagsAsync`.
9. [Classes/ScheduleClass.cs](FitnessStudioDcb/Classes/ScheduleClass.cs) and
   [Members/JoinStudio.cs](FitnessStudioDcb/Members/JoinStudio.cs): each starts a stream with
   `MartenOps.StartStream`, naming no tag.

## Things worth knowing

- **A forgotten tag is not an error.** A tag query that misses an event simply decides without it. That is why the
  tags here come from `[DcbTag]` members and tag rules, which can't be forgotten, and `WithTag()` is kept for the one
  tag nothing else could know.
- **Prefer the typed tag rule.** `TagWith<SpotBooked, MemberId>` and `TagWith<MemberJoined>` tag the same way, but only
  the typed one says which tag type it adds, so `describe-event-model` can report it. `MemberJoined` uses the untyped
  form only to show the difference. On Marten 10.0.0-rc.5 the typed overload is reached through a cast to
  `EventRegistry`; the next Marten 10 RC declares it on `opts.Events` ([marten#6243](https://github.com/JasperFx/marten/pull/6243)),
  and Program.cs has a TODO to drop the cast.
- **Several values of one tag type on one event need `TagTables`**, Marten's default storage mode. `HStore` mode
  refuses a `ClassCancelled` tagged with two members rather than dropping one.
- **No `RegisterTagType`, no tags.** A `[DcbTag]` member, a rule or a `WithTag()` never registers its tag type, and
  an event carrying a tag of an unregistered type throws when it is appended.
- **An HTTP endpoint isn't retried.** The retry policy applies to message handlers, so `CancelClass` decides again
  after a conflict, while `BookSpot` answers 409 and leaves the retry to its caller.
