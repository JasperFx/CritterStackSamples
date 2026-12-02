# CritterCrush — the spec-driven loop, run on a real board

CritterCrush is the Critter Stack's own dogfood for spec-driven development: an Event Model on a board, the
stubs and the specifications generated from it, the skeletons scaffolded from the model, and the
implementation filled in until the specifications pass. Eleven of the K9CRUSH board's 28 chapters are built
here, in batches, and every generated file was committed as the generator wrote it before anything was filled
in, so the hand work is the diff.

## Where it came from

The board is the K9CRUSH Event Model from
[Powerworks-Global/K9DatingApp](https://github.com/Powerworks-Global/K9DatingApp) (MIT): 28 chapters, 161
slices. Its export is committed as `models/K9CRUSH.emlang.v3.2026-07-31.yaml`; `models/README.md` records
where and when it came from and how to run the import again. Eleven chapters are built:

| Chapter | Slices | Why this one |
|---|---|---|
| **BookingAppointments** | 6 commands, 3 automations, 2 views | Every slice pattern, including automations triggered from other chapters and multi-stream views |
| **VolunteeringAndHomeChecks** | 7 commands, 1 view | It emits the event one of those automations waits for, so the cross-chapter link is a real link and not an integration contract |
| **FosteringADog** | 8 commands, 1 view | <!-- JEREMY: why --> Emits `DogPlacedInFoster`, which BookingAppointments' foster handover automation consumes |
| **SurrenderingYourDog** | 6 commands, 1 view | <!-- JEREMY: why --> Emits `SurrenderRequestReviewed`, which BookingAppointments' surrender intake automation consumes |
| **TheShelterRescueOrgSigningUp** | 8 commands (4 endpoints, 4 message handlers) | <!-- JEREMY: why --> Starts the `Shelter` and `DogListing` streams later chapters refer to |
| **ShelterManagingListings** | 3 commands, 1 view | <!-- JEREMY: why --> The listing's lifecycle and status |
| **TheWouldBeAdopter** | 2 commands, 2 views | <!-- JEREMY: why --> Starts the adoption `Application` stream |
| **CheckingApplicationStatus** | 1 command, 1 view | <!-- JEREMY: why --> The applicant's withdrawal and status page |
| **ShelterReviewsApplication** | 5 commands, 2 time-based automations, 1 view | <!-- JEREMY: why --> The shelter's review, with staleness scheduled as a return value |
| **ResumingADraftApplication** | 3 commands, 1 view | <!-- JEREMY: why --> Drafts before an application is submitted |
| **SurrenderingYourDogFullIntake** | 10 commands | <!-- JEREMY: why --> The per-shelter full intake that opens on an accepted surrender, on the same `Surrender` stream |

## The loop

```
models/K9CRUSH.emlang.v3.2026-07-31.yaml            the board's export, 161 slices
        │  critterstack import-event-model
        │    --strong-typed-ids --starts-stream RequestHomeCheck=HomeCheck
        ▼
CritterCrush/Features/{Chapter}/*.cs                the stubs, Identities.cs, one EventModelDefinition
                                                     per chapter
        │  dotnet run -- write-specs … --acts board  (WolverineFx.Bobcat.EventModel)
        ▼
CritterCrush.Specs/{Chapter}/*.cs                   85 specifications, one per board example, and the
                                                     spec project around them
        │  dotnet run -- scaffold
        ▼
Features/{Chapter}/*.cs                             HTTP endpoints for the person-triggered commands,
                                                     handlers for the automations, the Apply and Create
                                                     methods, every body a TODO
        │  the implementation, one slice at a time
        ▼
335 specifications: 317 green, 18 Pending, 0 failed
```

The first chapters were imported with the `bobcat` tool, `bobcat import-event-model`, which has since moved to
the `critterstack` CLI; the arguments are the same. Since WolverineFx 7.0.0-rc.4 the scaffold writes a
person-triggered (`Human`) command as the HTTP endpoint `write-specs` posts to, so the loop has no
`Human` to `Http` review edit between the import and the scaffold.

Of the 335, 85 are the generator's, one per board example, and 250 are hand-written beside them in the same
feature classes, for what the board never shows: each guard's refusal paired with `ThenNoEvents`, the 404 for
a write model that does not exist, the happy paths with their values pinned, the automations from their
trigger events through to the stream they start, and the multi-stream folds of the shelter queue and the
owner's page. 317 are green and 18 are Pending: generated specs whose board example cannot pass as drawn,
marked `[BobcatSpec(Pending = true)]` under the lifecycle rule in [`FRICTION.md`](FRICTION.md). None failed.
When the first two chapters were regenerated, every spec that was green before was green again, except two
whose rule no longer exists (below).

## What the generators decided, and what was corrected

The import reads a board that names no fields and no streams, so it infers aggregates and stream starts
from the examples and says so in `⚠` comments in the two definitions. Everything it inferred for these
chapters stood, with one question it asked out loud: Request Home Check's example gives an event from a
chapter not imported here, so the import could not tell whether the command appends to a home check or
starts one. `--starts-stream RequestHomeCheck=HomeCheck` is the answer.

Three edits were made to the generated definitions before scaffolding, each the one-line kind the
generator asks for:

- The thirteen person-triggered commands declare `TriggerKind.Http`. A person on the board imports as
  `TriggerKind.Human`, which until WolverineFx 7.0.0-rc.4 the scaffold turned into a message handler;
  `write-specs --acts board` had already written their acts as POSTs at the scaffold's routes, so the
  declaration says what the specs say. On rc.4 the scaffold writes `Human` as the endpoint too, and the
  declarations stay.
- The two appointment views and the applications queue declare the events they fold with `.On<T>()`. The
  board draws the events and the views but does not connect them (My Appointments consumes nothing at all,
  which the import reports), and a view with no declared events gets no `Apply` methods and no spec.
- `AppointmentsQueue` is keyed by shelter, not by appointment, so its declared identity is a `Guid`.

One correction to what `write-specs` wrote for the spec project, visible in the commit history: Alba
`9.0.0` in place of the generated `8.5.2`, which `WolverineFx.Bobcat.Http 7.0.0-rc.1` rejected as a downgrade.
`TestSupport.cs` is as generated. Its `services.MartenDaemonModeIsSolo()` was taken out on Marten 10.0.0-rc.3,
where it replaced the store's projection coordinator with one nothing in the suite drives, so no daemon ran
and every read-model wait timed out; Marten 10.0.0-rc.4 carries the fix, and the call is back.

Both are filed upstream, with the root cause and this sample as the reproduction:
the Alba pin is JasperFx/wolverine#6023; the fixture's MartenDaemonModeIsSolo() is JasperFx/wolverine#6024
(the template) and JasperFx/marten#6200 (the helper itself swapped in an ExplicitProjectionCoordinator that
nothing starts; fixed by JasperFx/marten#6201 in Marten 10.0.0-rc.4, which is why the call is back). Two more came out of the same run: the re-import's `slice-aggregate-differs` false positive
for a chapter default written as `model.ForAggregate<T>().IdentifiedBy<TId>()` is JasperFx/bobcat#865
(JasperFx/wolverine#6025 points at it; fixed in Bobcat 1.2.2: re-running the import on the 1.2.2 tool and
`write-specs` on Bobcat.EventModel 1.2.2 report none of the nine, while rc.1's floated 1.1.0 still does), and `ThenReadModel<T>(id, ...)` having no load path for a
strong-typed id, which is why the queue specs use `ThenSingleReadModel`, is JasperFx/wolverine#6026.

## Decisions worth reading before the code

| Decision | Why |
|---|---|
| **One purpose-tagged `Appointment`**, `Kind` + `SourceId` | The board asks for it in prose: one generic appointment concept reused across three automation entry points rather than three booking flows |
| **`OwnerId` and `ShelterId` on every appointment event** | Both views fold many appointment streams into one document and can only route an event that carries the id they group by |
| **The appointment's stream id IS the id of the thing that asked for it** | An assignment, a foster application or a surrender request. Nothing upstream invents an appointment id, and a redelivered trigger collides on `StartStream` instead of quietly booking a second visit |
| **`WasConfirmed` on `AppointmentCancelled`** | The one closing event reachable from either queue bucket, and a counting projection has no prior state to consult. The aggregate knows, so the aggregate says |
| **`AcceptHomeCheckAssignment` decides over two streams** | The board's example gives both `HomeCheckRequested` and `VolunteerApproved`, so the import declared both aggregates and the spec arranges both. An unapproved volunteer is refused; the volunteer's own stream gains nothing |
| **Strong-typed identities** | `AppointmentId`, `HomeCheckId`, `VolunteerApplicationId` in `Identities.cs`, threaded through every command, aggregate, read model and spec by `--strong-typed-ids` |

Two guards from the previous version of this sample are gone, because the board's commands no longer carry
the ids they relied on: `ApplyToVolunteer` and `RequestHomeCheck` now mint their own identities, as the
scaffold wrote them, so "applying twice" and "requesting the same home check twice" have nothing to collide
on. The board does not show either refusal.

Those two were hotspots on the old curated model. If the one-application-per-person rule still
matters, it wants a lookup by applicant rather than the stream id, and a spec.

## Where the two chapters meet

`AcceptHomeCheckAssignment` (Volunteering) appends `HomeCheckAssignmentAccepted`; Marten forwards it to
Wolverine, where `ProposeHomeCheckAppointmentHandler` turns it into the `ProposeHomeCheckAppointment`
command and the command's handler starts the appointment stream. The specification
`accepting_an_assignment_books_the_home_check_as_an_appointment` is the only one that crosses the boundary
at runtime: a POST to Volunteering, the automation two hops later, and an assertion on the owner's page
after the async projection. The other two automations are triggered by events from chapters this model
does not build, so their trigger records (`DogPlacedInFoster`, `SurrenderRequestReviewed`) are inbound
contracts kept beside the slice that consumes them.

`dotnet run --project CritterCrush -- describe-event-model` prints the declared model merged with what
Wolverine and Marten derive from the code. It reports no hotspots: the code does what the board said.

## Friction log

[`FRICTION.md`](FRICTION.md) records, chapter batch by chapter batch, every workaround the skills and
generators needed, the upstream issues filed for them, and where the next batch starts.

## Running it

```bash
docker compose up -d
```

```bash
dotnet test --project CritterCrush.Specs
```

```bash
dotnet run --project CritterCrush
```

Postgres is on port 5433 from the repository's `docker-compose.yml`; the application creates its own
database on first start. `global.json` selects the Microsoft.Testing.Platform runner, which is what lets
`dotnet test` run this xUnit v3 project; `--filter-class "*confirm_appointment"` narrows it to one slice.
`dotnet run` uses the Development profile in `Properties/launchSettings.json`; Wolverine 7's Production
profile loads pre-generated code, so a production build runs `dotnet run -- codegen write` first.

## Versions

| | |
|---|---|
| Bobcat | 1.2.6 (`Bobcat`, `Bobcat.Xunit`, `Bobcat.Generators`; `Bobcat.EventModel` 1.2.6 through `WolverineFx.Bobcat.EventModel`, which `write-specs` runs on); the first two chapters were imported with the `bobcat` tool `Bobcat.Console` 1.2.0, batches 1 to 3 with 1.2.2, batch 4 with 1.2.5 |
| Wolverine | 7.0.0-rc.4 (`WolverineFx.Http.Marten`, `WolverineFx.RuntimeCompilation`, `WolverineFx.Bobcat`, `WolverineFx.Bobcat.Http`, `WolverineFx.Bobcat.EventModel`) |
| JasperFx.Events | 3.20.1, through Wolverine and Marten |
| Marten | 10.0.0-rc.4, through `WolverineFx.Http.Marten` |

`write-specs --acts board` (JasperFx/wolverine#6004) is in rc.2, where `board` is the default; the
committed specs were written with a local build of `main` before rc.2 shipped. Everything committed builds
and runs on the released packages.

## The parked v1

`../CritterCrush.v1-parked/` is the hand-written review vehicle that proved the idioms and the tooling. It
did its job; this is the version the pipeline built.
