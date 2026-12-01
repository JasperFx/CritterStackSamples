# Friction log

Every place the `critterstack-sdd-*` skills, `bobcat import-event-model`, `write-specs` or
`wolverine scaffold` made the chapter work go around something, batch by batch: what was run, what
happened, what was done instead, and the upstream issue when one was filed.

Starting point (2026-11-30): two chapters (BookingAppointments, VolunteeringAndHomeChecks), 19 slices,
63 specifications green on WolverineFx 7.0.0-rc.2, Marten 10.0.0-rc.4, Bobcat 1.2.4.

<!-- JEREMY: this file is a working log, kept factual; any framing of it is yours. -->

## Progress

| Batch | Chapters | PR |
|---|---|---|
| 1 | FosteringADog, SurrenderingYourDog: 16 slices, 17 generated + 45 hand-written specs (125 in the suite) | [#37](https://github.com/JasperFx/CritterStackSamples/pull/37) |

## Open defects

| Issue | Symptom | Workaround in this sample |
|---|---|---|
| [JasperFx/bobcat#888](https://github.com/JasperFx/bobcat/issues/888) | the import reuses a type from another chapter and writes no `using` for it (CS0246) | the `using` by hand (batch 1, item 1) |
| [JasperFx/wolverine#6075](https://github.com/JasperFx/wolverine/issues/6075) | `write-specs` leaves a command's `{Aggregate}Id` identity unbound on the act | one `.With` on the generated act (batch 1, item 2) |

## Batch log

### Batch 1: FosteringADog, SurrenderingYourDog

Run with the `bobcat` global tool `Bobcat.Console` 1.2.2 (the first two chapters used 1.2.0), `write-specs` and
`scaffold` from WolverineFx 7.0.0-rc.2 (`Bobcat.EventModel` 1.2.2 through it), Bobcat 1.2.4, Marten 10.0.0-rc.4.
16 slices (14 commands, 2 views), 17 generated specifications, 45 hand-written; 125 of 125 green.
`describe-event-model --hotspots-only`: 0 slices.

**The import's answers.** The import asked no stream-start question (no `stream-start-from-unimported-chapter`):
every example's earlier event is in its own chapter. One guess was overridden. It named FosteringADog's
aggregate `Foster` ("the subject 7 of its 8 events share"), which made `PlaceDogInFoster(FosterId Id, Guid
DogListingId, Guid FosterApplicationId)`: two ids for the one stream, because the board's own prop is
`fosterApplicationId`. Answered with `--starts-stream ApplyToFoster=FosterApplication` and
`--aggregate {ReviewFosterApplication, ApproveFosterCaregiver, RejectFosterApplication, PlaceDogInFoster,
MarkFosterDogReadyForAdoption, ConvertFosterToAdoption, EndFosterPlacement}=FosterApplication`, the same flags
passed to `write-specs`; the board's `fosterApplicationId` then became the identity member and the queue's key.
A trial import into a scratch copy came first, since the import has no dry run. `Surrender` was kept: it
matches the chapter's own `surrenderId` prop.

**1. The import reused existing types from another chapter and the app stopped building (Bobcat,
[JasperFx/bobcat#888](https://github.com/JasperFx/bobcat/issues/888)).** BookingAppointments already declared placeholder copies of `DogPlacedInFoster` and
`SurrenderRequestReviewed`. The import did not write the real events into the new chapters; it said, in the text
report only (no callout code in `--json`), `Left DogPlacedInFoster out of Features/FosteringADog/PlaceDogInFoster.cs:
Features/BookingAppointments/ProposeFosterHandoverAppointment.cs already declares it`, and then referenced both
types from `FosteringADogModel` / `SurrenderingYourDogModel` without a `using CritterCrush.BookingAppointments;`:
CS0246 twice. `write-specs` runs inside the app, so nothing after the import can run until it builds. Repro: a
project with `record E(...)` in `Ns.ChapterA`, a board whose ChapterB emits `E`, `bobcat import-event-model …
--chapter ChapterB`. Workaround: the two `using` lines (9e68447), then, while implementing, the events moved by
hand into the chapters that emit them (a554780). The scaffold, run later, did write the `using` it needed into the
aggregate and endpoint files.

**2. `write-specs` did not bind PlaceDogInFoster's act to the stream it arranges (Wolverine `write-specs`,
[JasperFx/wolverine#6075](https://github.com/JasperFx/wolverine/issues/6075)).** Every sibling spec acts with `.With(x => x.Id, theFosterApplication)`; PlaceDogInFoster's identity
member is `FosterApplicationId` (the board's prop, typed `FosterApplicationId` by `--strong-typed-ids`), and the
generated act is `WhenPosted(Specify<PlaceDogInFoster>(), …)` with nothing bound: Wolverine answers 400, "The
identity of the FosterApplication to write to is missing from the request". The import's `Shape` also left the
member without `.Identity()`. Declaring it (32fe21e), deleting the spec file and re-running `write-specs` with the
batch's exact flags regenerated the spec byte for byte as before, so `write-specs` does not read the identity from
the definition. Repro: aggregate `X` with `--strong-typed-ids`, a single-stream command whose board props include
`xId` (and so no `Id`), an example giving an `X` event first. Workaround: the one `.With` on the act, in its own
commit (369e35c, after f6d2ba8 and its revert 4048d8d); no assertion changed. AcceptHomeCheckAssignment binds its
`{Aggregate}Id` members only because it decides over two streams.

**3. A second `write-specs` run reports the review step as board drift (skill-guidance gap / tooling noise).**
After the review edits the skills prescribe, the re-run printed `slice-trigger-differs` for all 14 `TriggerKind.Http`
declarations, `slice-role-removed-on-board` ("the board no longer gives slice FosterApplicationsQueue
On(FosterApplicationReviewed)…") for the `.On<T>()` additions the board never had, and `field-removed-on-board`
for every member added by hand (40 lines; the first run already printed 8 for the BookingAppointments placeholders).
Each says "the declaration was left" or "nothing was removed", so nothing broke; but on a first import "no longer
gives" is wrong, and the documented edits are indistinguishable from real drift.

**4. Smaller.** The first `write-specs` run wrote 16 new files and also said "Merged new specifications into 1 file(s)
that already exist. Kept 1": both AcceptDogSurrender examples go into one new file, reported as a merge. The
generated `LinksToSpecification` bodies say `Act = MessageReceived(...)`, so `describe-event-model` prints "when:
ApplyToFoster received" for specs `--acts board` wrote as POSTs. `write-specs` now writes `ThenReadModel<T>(id)` for
the two strong-typed queues, and it passes on rc.2, where the Volunteering queue specs needed `ThenSingleReadModel`
for JasperFx/wolverine#6026.

**The two cross-chapter links.** The placeholders in BookingAppointments are gone; `DogPlacedInFoster` lives in
FosteringADog, `SurrenderRequestReviewed` in SurrenderingYourDog, one type each, so no event alias collision. Each
event mints the id that becomes the appointment's stream (`PlacementId`, `IntakeId`): the FosterApplication and
Surrender streams own their ids, and Marten's stream id space is global, so the appointment cannot reuse them. The
automation commands carry `PlacementId` / `IntakeId` where they carried `FosterApplicationId` / `SurrenderRequestId`;
the two hand-written automation specs construct the real events. New cross-chapter specifications:
`placing_a_dog_in_foster_books_the_handover_as_an_appointment` and
`reviewing_a_surrender_request_books_the_intake_as_an_appointment`. Fields the board does not name, added because
the appointment needs them: `ShelterId` and `ProposedFor` on `PlaceDogInFoster` and `ReviewSurrenderRequest` (the
board gives Review Surrender Request no body), `ApplicantOwnerId` on `ApplyToFoster`, `OwnerId` on
`RequestDogSurrender` (the queues show both).

**Board discrepancy.** BookingAppointments' Propose Surrender Intake Appointment is `triggeredBy:
SurrenderingYourDogFullIntake (Review Surrender Request)`, but Review Surrender Request is a step of
SurrenderingYourDog; FullIntake has no such step. The automation consumes SurrenderingYourDog's event; the
declared trigger label keeps the board's text.

**Deferred cross-chapter links** (`cascadedTo:` into chapters not built; not board slices, not built):
`DogPlacedInFoster` → ShelterManagingListings (Update Listing Status → InFoster); `FosterDogMarkedReadyForAdoption`
→ ShelterManagingListings (Update Listing Status → Available); `FosterConvertedToAdoption` → TheWouldBeAdopter
(Submit Application); `DogSurrenderAccepted` → ShelterManagingListings (Add Dog Listing, status NotReadyYet).
