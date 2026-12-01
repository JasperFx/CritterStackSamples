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
| 2 | TheShelterRescueOrgSigningUp, ShelterManagingListings: 12 slices, 18 generated (6 as acceptance, not yet passing) + 40 hand-written specs (183 in the suite, 177 green) | pushed to main |

## Open defects

| Issue | Symptom | Workaround in this sample |
|---|---|---|
| [JasperFx/bobcat#888](https://github.com/JasperFx/bobcat/issues/888) | the import reuses a type from another chapter and writes no `using` for it (CS0246) | the `using` by hand (batch 1, item 1) |
| [JasperFx/bobcat#889](https://github.com/JasperFx/bobcat/issues/889) | `--aggregate` does not override the stream-start inference for a given-less example | the definition edited to `.Against<DogListing>()` (batch 2, item 1) |
| [JasperFx/wolverine#6077](https://github.com/JasperFx/wolverine/issues/6077) | `write-specs` writes ordinary specs for board examples that cannot pass; folded steps' props never reach the act | six specs as `Lifecycle.Acceptance`; two acts given their status by hand (batch 2, items 4 and 5) |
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

### Batch 2: TheShelterRescueOrgSigningUp, ShelterManagingListings

Run with the `bobcat` global tool `Bobcat.Console` 1.2.2, `write-specs` and `scaffold` from WolverineFx 7.0.0-rc.2,
Bobcat 1.2.4, Marten 10.0.0-rc.4. 12 slices (11 commands, 1 view): TheShelterRescueOrgSigningUp 8 commands
(4 endpoints, 4 message handlers), ShelterManagingListings 3 commands and 1 view. 18 generated specifications
(15 bound to slices, 3 in `ShelterManagingListingsUnattached`), 40 hand-written. The suite: 183, 177 green;
the 6 red are generated specifications the board's examples make unsatisfiable (item 5), left red and reported,
not loosened. `describe-event-model --hotspots-only`: 0 slices.

**The import's answers.** A trial import into a scratch copy, with no answers, inferred one aggregate, `Shelter`
("the subject 7 of its 13 events share"), for all 13 events of both chapters: `DogListingAdded` joined the
Shelter stream because the Add Dog Listing example gives `ShelterAccountCreated` first, and so did
`ListingStatusUpdated` and its blocked event; `EditDogListing` and `RemoveDogListing` started a separate
`DogListing` stream; `UpdateListingStatus` decided against `Shelter` and `Application` (several-streams, plus a
`stream-start-from-unimported-chapter` callout: `ApplicationApproved`, given by one of its examples, comes from
ShelterReviewsApplication). Answered with

```
--starts-stream AddDogListing=DogListing
--aggregate AddDogListing=Shelter EditDogListing=DogListing RemoveDogListing=DogListing UpdateListingStatus=DogListing
```

and the same flags to `write-specs`. A dog listing is its own stream, with the shelter's id as a field: the board's
FosteringADog and SurrenderingYourDogFullIntake notes both speak of "an EXISTING DogListing" with a status of its
own, and a shelter has many. `AddDogListing=Shelter` beside the stream start makes the slice read the shelter it
lists for, and it made `write-specs` bind `.With(x => x.ShelterId, theShelter)` on the act (a several-streams act);
without it the act left `ShelterId` random against an arranged Shelter stream. `UpdateListingStatus` decides against
the listing only, not `Application` too: a third trial with `UpdateListingStatus=Application` as well made the
"currently adopted" example satisfiable as generated, but only by putting an `ApplicationId` on every manual status
change, which the board's command does not have. `Shelter` was kept: the chapter's own name for the account.

Coordinator's expectations, as they came out: the two Verify Shelter steps fold into one slice with two events and
both examples in one class (`shelter_reverified`, `shelter_verified`). Add Dog Listing folds into
TheShelterRescueOrgSigningUp ("Kept chapter 'TheShelterRescueOrgSigningUp'"), and ShelterManagingListings' own
DogListingAdded example is not attached ("already exists on slice 'AddDogListing' — kept the first"). Update Listing
Status folds only its two ShelterManagingListings steps: with `--chapter` naming these two chapters, the
SurrenderingYourDogFullIntake step and its example (`DogListedForAdoptionAfterIntake`, given
`OwnershipTransferred`) are not attached, so that stream question did not arise; ShelterReviewsApplication's
`ApplicationApproved` did instead. The tests `ApplicationsCancelledForRemovedListing` and
`ApplicantNotifiedOfListingChange` "name no known slice — not attached": the board's prose makes them two automations
on `DogListingRemoved` / `DogListingEdited`, cascading into Notifications (ApplicationCancelledV1,
ApplicationListingChangedV1) and, for the cancellations, TheWouldBeAdopter's applications; none is built, so neither
automation is.

**1. `--aggregate Slice=Type` does not stop a given-less example from starting the stream (Bobcat import,
[JasperFx/bobcat#889](https://github.com/JasperFx/bobcat/issues/889)).** `bobcat help import-event-model` says `--aggregate` is "the aggregate a slice decides against", which
"wins over the one inferred". For `EditDogListing` and `RemoveDogListing`, whose board examples give no earlier event,
the report said `aggregate(s) DogListing from --aggregate / --starts-stream` and the definition still said
`.StartsStream<DogListing>()`, with no `Id` on either command and no `inferred-stream-start` callout in `--json` to
say so. `write-specs` (same flags) then asserted `ThenStreamIsStartedWithEvents<DogListing>` with nothing bound on
the act. There is no flag that says "appends". Repro: a board with `c: X/Edit Thing`, `e: X/Thing Edited` and a test
`when: Edit Thing, then: Thing Edited` with no `given`; `bobcat import-event-model … --aggregate EditThing=Thing`.
Expected `.Against<Thing>()` and `EditThing(ThingId Id)`. Workaround: the one-line review edit to `.Against<DogListing>()`
and an `Id` in the Shape (33663c6); the two generated specs stay red (item 5).

**2. Commands with no board screen get no trigger, and the scaffold will not choose one (skill-guidance gap).**
Verify Shelter, Create Shelter Account, Approve Shelter Account and Reject Shelter Application have no `t:` before
them, so the import wrote no `.TriggeredBy(…)`; `scaffold --dry-run` reported each as `UNKNOWN … trigger Unknown --
Declare .TriggeredBy(TriggerKind.Http) or .TriggeredBy(TriggerKind.MessageHandler)`, and `write-specs --acts board`
wrote their acts as `WhenReceived`. The skills' review step covers `TriggerKind.Human` → `Http` only. Declared
`TriggerKind.MessageHandler`, matching the specs (b07f8a3); the four are message handlers refusing with
`HandlerContinuation.Stop`, and `ThenCommandRefused()` also passes for a missing stream (Wolverine drops the message).
A board reading would make an admin action an endpoint; the specs decided it here.

**3. The import declared every later event in the chapter as emitted by Update Listing Status (import inference).**
`ApplicationsCancelledForRemovedListing` and `ApplicantNotifiedOfListingChange` follow the blocked event in the
chapter's steps, so the definition had `UpdateListingStatus` emit them on the DogListing stream. Removed in the review
commit (33663c6); the stubs stay, emitted by nothing, documented as the unbuilt automations' events.

**4. Two partial objects given the values the behaviour has (write-specs; the skills' legitimate edit).** In one commit
(7049599), no assertion changed:
- `listing_status_update_blocked_when_target_is_adopted` acts with `.With(x => x.Status, DogListingStatus.Adopted)`.
  The two Update Listing Status steps fold into one slice and a board test names the command, not the step, so the
  blocked step's `status: Adopted` never reaches the act. Unspecified, `Status` fills as the enum's first value,
  `Available`, and the example is indistinguishable from `listing_status_updated`. A `string` Status would have
  filled as `""`.
- `listing_status_update_blocked_when_currently_adopted` gives its `ApplicationApproved` the listing's id. The import
  put `ApplicationApproved` on an `Application` stream of its own (by its name; it is ShelterReviewsApplication's
  event, so rightly), and arranged it there with nothing linking it to the listing. The implementation reads approvals
  through `ListingAdoption`, an inline multi-stream projection keyed by `DogListingId` (strong-typed identity works
  there on rc.4), because ShelterReviewsApplication's cascade of Adopted into the listing is not built.
`write-specs` also wrote the `ApplicationApproved` stub itself ("Stubs …: wrote 1"): the import named the event in a
given and wrote no type for it.

**5. Six generated specifications the board's examples make unsatisfiable ([JasperFx/wolverine#6077](https://github.com/JasperFx/wolverine/issues/6077)).**
Their bodies and assertions are as generated; each one's `[Fact]` is `[BobcatSpec(Lifecycle = Lifecycle.Acceptance)]` with
a comment naming why, so it runs on every run and Bobcat reports `acceptance spec, not yet passing: …` (xUnit counts
it skipped) instead of failing the build. When a tooling fix makes one pass, Bobcat says it is ready to promote:
put `[Fact]` back. The suite: 183, 177 green, 6 acceptance-not-yet-passing, 0 failed.
- `edit_dog_listing.dog_listing_edited`, `remove_dog_listing.dog_listing_removed`: item 1. Wolverine answers 400,
  "The identity of the DogListing to write to is missing from the request"; the assertion expects a new stream. The
  board's examples omit the listing being edited or removed.
- `shelter_dog_listings_feature.shelter_dog_listings`: the board's view example has no given, so the spec is
  `ThenSingleReadModel<ShelterDogListings>()` on an empty store: "Expected exactly one ShelterDogListings document, but
  there is none. The scenario has no stream to read by". The import reported the view as consuming no event; the
  review's `.On<T>()` lines fix the model, not the already-written spec. Three hand-written view specs cover it.
- `shelter_managing_listings.applications_cancelled_for_removed_listing`,
  `…applicant_notified_of_listing_change`: given/then examples with no `when`, so the specs have no act and Bobcat
  says "Expected an act to judge, but no act has run. A step about what the act did needs a When first." They would
  stay red with the automations built. Repro for `write-specs`: a test with `given` and `then` only, naming no command
  (an automation the board did not declare as a slice); it writes a spec with no act rather than a Pending stub.
- `shelter_managing_listings.dog_listing_added`: the unattached duplicate of the Add Dog Listing example, written
  `WhenReceived` on the `CritterCrushSpec` base (no slice, so no trigger for `--acts board`), with `ShelterId` random:
  `IndeterminateRoutesException` for AddDogListing, an endpoint. Switching the act to `WhenPosted` would still be
  refused, since the endpoint 404s an unknown shelter, which the bound example's given (`ShelterAccountCreated`) says
  matters.

**6. Smaller.** The scaffold wrote `[WriteModel] Shelter` on AddDogListing, which only reads the shelter and starts
the listing; changed to `[ReadModel]`. The import's report said "merged new types into 1" with no existing file
changed but `Identities.cs`; `write-specs` again said "Merged new specifications into 1 file(s) that already exist.
Kept 1" for a run that wrote only new files (batch 1, item 4). `describe-event-model` shows the Inline write-model
snapshots (`Shelter` here) as derived `[View]` slices "handled by: nothing yet", as it does for the earlier chapters'
queues. No CS0246 this batch (bobcat#888): no type was reused across chapters, and the reused `Application` stub lives
in the root namespace. JasperFx/wolverine#6075 did not recur: no single-stream command's identity is a board prop.

**Strong-typed ids across chapters.** The import added `ShelterId` and `DogListingId`, but the earlier chapters carry
the same ids as `Guid`: `PlaceDogInFoster.DogListingId`, `ShelterId` on the appointment events, `ApplyToFoster`,
`ReviewSurrenderRequest`, `Surrender.ShelterId`. Left as they are; a cascade between the chapters converts.

**Deferred cross-chapter links, still deferred** (the board declares no slice for them): `DogPlacedInFoster` →
Update Listing Status → InFoster; `FosterDogMarkedReadyForAdoption` → Available; `DogSurrenderAccepted` → Add Dog
Listing, NotReadyYet; SurrenderingYourDogFullIntake's Finalize Ownership Transfer → Available and Record Euthanasia
Outcome → Remove Dog Listing (reason euthanized); ShelterReviewsApplication's approval → Adopted. The values exist on
what is built: `DogListingStatus` has `InFoster`, `Available`, `NotReadyYet` and `Adopted`, and `AddDogListing`
always starts a listing `NotReadyYet`. What they lack: `DogSurrenderAccepted` carries no shelter id or dog details
(`AcceptedAt` only; the Surrender aggregate has `DogName` and `ShelterId`), `RemoveDogListing` has no reason, and the
FosteringADog events carry the listing id as a `Guid`. The board's FosteringADog deviation (no manual status change
while a foster caregiver is set) is not built, since the foster link into the listing is not.
