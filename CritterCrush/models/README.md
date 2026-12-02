# The board

`K9CRUSH.emlang.v3.2026-07-31.yaml` is the K9CRUSH Event Model, as exported from its eventmodelers.ai
board: 28 chapters, 161 slices, emlang YAML. It is the input to everything under `../CritterCrush/Features/`
and `../CritterCrush.Specs/`; nothing here is curated by hand, and the curated `.emodel.yaml` format this
folder used to carry is retired.

| | |
|---|---|
| Source | [Powerworks-Global/K9DatingApp](https://github.com/Powerworks-Global/K9DatingApp), `Spec/K9CRUSH.emlang.v3.2026-07-31.yaml` (MIT) |
| Upstream commit | `45ce8bf3786af3a58d3351acad9ec1a8bd44d834`, 2026-07-31 ("sync v3 emlang spec with the eventmodelers board, rename to dated snapshot") |
| Fetched | 2026-11-28, byte for byte |

The file is a dated snapshot by the upstream repository's own convention: a later re-sync of their board
arrives as a new dated file, not an edit to this one. To pick it up, fetch it beside this one and run the
import again against the new file.

## Re-running the import

Eleven of the board's 28 chapters are built here, imported in a starting pair and four batches, numbered as in [`FRICTION.md`](../FRICTION.md):

| Batch | Chapters |
|---|---|
| start | `BookingAppointments`, `VolunteeringAndHomeChecks` |
| 1 | `FosteringADog`, `SurrenderingYourDog` |
| 2 | `TheShelterRescueOrgSigningUp`, `ShelterManagingListings` |
| 3 | `TheWouldBeAdopter`, `CheckingApplicationStatus`, `ShelterReviewsApplication` |
| 4 | `ResumingADraftApplication`, `SurrenderingYourDogFullIntake` |

The commands below are the starting pair's, from the sample's root. Each later batch ran the same three steps with
`--chapter` naming only its own chapters and its own `--starts-stream` and `--aggregate` answers, which
[`../FRICTION.md`](../FRICTION.md) records under that batch's heading.

```bash
critterstack import-event-model models/K9CRUSH.emlang.v3.2026-07-31.yaml \
  --model CritterCrush --namespace CritterCrush --out ./CritterCrush \
  --chapter BookingAppointments VolunteeringAndHomeChecks \
  --strong-typed-ids --starts-stream RequestHomeCheck=HomeCheck
```

```bash
dotnet run --project CritterCrush -- write-specs "$PWD/models/K9CRUSH.emlang.v3.2026-07-31.yaml" \
  --model CritterCrush --namespace CritterCrush --out "$PWD/CritterCrush" \
  --chapter BookingAppointments VolunteeringAndHomeChecks \
  --strong-typed-ids --starts-stream RequestHomeCheck=HomeCheck --store marten --acts board
```

```bash
dotnet run --project CritterCrush -- scaffold --dry-run
```

Both generators are additive without `--force`: an existing stub, declaration or spec is never changed, a
new slice, type or example is appended. Never pass `--force` here; the stubs carry the implementation now.
`write-specs` runs inside the application (it is a command of the `WolverineFx.Bobcat.EventModel` package),
so it resolves relative paths from the project directory; the absolute paths above are why.

`--starts-stream RequestHomeCheck=HomeCheck` answers the one question the import asked: the board's example
for Request Home Check gives an `ApplicationReviewed` event from a chapter that is not imported here, so the
import could not tell whether the command appends to a home check or starts one. It starts one.

`--acts board` (JasperFx/wolverine#6004) is in `WolverineFx 7.0.0-rc.2`, which this sample pins, and `board`
is its default. The committed specs were written with a local build of `main` before rc.2 shipped; on rc.1
the command ran without the flag and wrote every act as `WhenReceived`. The sample itself builds and its
specs run on the released packages alone.
