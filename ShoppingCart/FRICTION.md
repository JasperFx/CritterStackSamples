# Friction log

Every place where the JasperFx AI skills, `scaffold --pending-specs`, Bobcat or the Critter Stack made the work go
around something while this sample was built. For each one: what happened, what was done instead, and whether an
issue exists.

Built on 2026-12-15 with JasperFx.AiSkills 1.19.0, WolverineFx 7.1.1 (Marten 10.1.0, JasperFx 3.24.2, Bobcat.EventModel
1.3.5 through WolverineFx.Bobcat.EventModel), Bobcat 1.4.0 in the spec project, and Kafka 4.0. The steps were the
skills' workflow:

1. `critterstack-sdd-event-model-from-conversation`;
2. `scaffold --pending-specs`;
3. `critterstack-sdd-specs-from-model`;
4. `critterstack-sdd-code-from-specs`.

Result: 14 slices, 20 rules, 6 refusals, 20 open questions, and 38 specifications, 37 green.

## Open defects

| Issue | Symptom | Workaround in this sample |
|---|---|---|
| [JasperFx/wolverine#6517](https://github.com/JasperFx/wolverine/issues/6517), fixed on main by [#6518](https://github.com/JasperFx/wolverine/pull/6518), not released yet | With `IncludeExternalTransports = false`, the tracked session records every message sent to a broker as scheduled. `ThenMessageSent<ExternalCartPublished>()` then fails with "one was SCHEDULED for later", although the cart reached `published_carts` (checked on the broker: plain JSON, no headers) | none. `a_submitted_cart_is_published_to_the_order_system` stays red until the release, because the specification is right |

## Possible problems, not reported yet

| What happened | What was done |
|---|---|
| The new-project skill's default, `UseWolverineManagedEventSubscriptionDistribution = true`, together with Bobcat's `ResetAsync()` before every spec. The reset pauses the projection coordinator, but Wolverine's agents start the shards again behind it. The first run logged `ProgressionProgressOutOfOrderException` ("Expected floor 3 but it had already moved"), then the shards stopped, and every spec on an async view ended in `ProjectionCatchUpTimeoutException` | `AddAsyncDaemon(DaemonMode.Solo)`, as CritterCrush does. The sample runs on one node |
| A translation declared `TriggeredBy("…", TriggerKind.External).ExternalSystem("…", Inbound)` (the from-conversation skill's pass 2), next to a listener marked `.ExternalSystem("…")`, gives a `SourceDisagreement` hotspot per translation: declared External, derived MessageHandler. JasperFx splits "who" from "how" only for `Human` (`TriggerKindCompatibility.SplitsWhoFromHow`), but an outside system is a "who" too. The derived slice even shows `external: Inventory system (Inbound)` | kept the declarations. The two hotspots stay |
| An automation hears its trigger event through event forwarding, so it has a handler for the event (`PriceChangedHandler`, `PublishCartHandler.Handle(CartSubmitted, …)`). A derived slice is named after its message type, and slices merge by name. So those two handlers become slices of their own, `PriceChanged` and `CartSubmitted`, outside any chapter, next to the declared automations `ArchiveItem` and `PublishCart` they belong to. No declaration or attribute can claim them for the automation. HotelManagement has the same shape | none. They are not hotspots, but the canvas shows two slices that aren't in the model |
| A raw JSON message through a real broker breaks two things in a Bobcat act. First, the tracked session waits for the sent envelope's id to be received, but `ReceiveRawJson` builds a new envelope (a new id, and `id` is a reserved header anyway), so `WhenPublished` through Kafka always timed out after 5 s. Second, an act's own events are the commits whose envelope holds the very object it dispatched (`ReferenceEquals`), so after a broker round trip `ThenEvents` would see none | the translation specs act locally (`WhenPublished`, as generated). One extra example per translation sends plain JSON to the topic with `WhenTracked(…, bus => bus.BroadcastToTopicAsync(…), t => t.WaitForExecutionOf<T>())`, because `WhenTracked` owns every commit |
| `IncludeExternalTransports`, on by default in Bobcat, waits until a message sent to Kafka is received by this application. The cart's publish goes to the order system and never comes back, so the publish spec and both submit specs timed out | `IncludeExternalTransports = false` in both spec bases, with a comment. This is what exposed wolverine#6517 |

## `scaffold --pending-specs` (WolverineFx 7.1.1)

- **The automation skeleton stopped the host.** For `Automation("ArchiveItem").On<PriceChanged>()` with
  `Command<ArchiveItem>()` against `Cart`, the scaffold wrote `Handle(PriceChanged, [WriteModel] Cart)`. A price change
  has no cart: it fans out to every cart that holds the product. Wolverine could not find an aggregate id
  ("Unable to determine an aggregate id for the parameter 'cart'") and stopped the host while warming up, so every
  specification failed in the first run, not only that slice's. The skeleton never issues the declared command either.
  The shape that works is CritterCrush's, written by hand: the trigger handler returns the command, and the command's
  handler decides against the cart.
- **Translations get nothing.** No handler and no pending spec. The dry run says so.
- **Two layouts.** Endpoints and `Apply` methods went into the existing chapter stub files (`Items/Stubs.cs`,
  `Submission/Stubs.cs`), and the automations and queries into new `Features/<Chapter>/` files. The sample was rewritten
  into one folder per chapter and one file per slice.
- **The spec project pins some versions and not others.** The scaffold reads `BobcatVersion` from
  `Directory.Build.props` (and defaults it to 1.3.5), but writes `xunit.v3` 4.0.2 and Alba 9.0.0 as literals.
- **`TestSupport.cs` calls `DisableAllExternalWolverineTransports()`.** SAMPLE-STANDARD wants a broker sample's tests
  on the real broker. The call was removed by hand.
- **The view spec for a live view uses `ThenReadModel<T>`,** which loads a stored document. A live aggregation (the
  book's live report) stores none, so the Cart Items specs use `ThenSingleReadModel<T>`, which reads through
  `FetchLatest`.

## Where the skills were thin

- **Two swimlanes, one key.** The book keeps two streams per product, Inventory and Pricing, both keyed by the product's
  id. Marten's stream ids are unique across stream types, and a natural key must be an int, a long or a string, while
  the book's product ids are UUIDs. No skill covers this case. The sample records both translations into one `Product`
  stream ([BOOK.md](BOOK.md)).
- **`[Entity]` is required by default.** `AddItem` looks up the product's Inventories with `[Entity]`, and answered 404
  for a product the inventory system had never reported (three specs). `critterstack-sdd-code-from-specs` lists
  `[Entity(Required = true)]` under "404", but doesn't say that `Required = true` is the default. Fixed with
  `Required = false` and a nullable rule.
- **The raw JSON and outbound-only cases above** are in no skill. `wolverine-integrations-kafka` shows `ReceiveRawJson`
  and `PublishRawJson`. `critterstack-sdd-bobcat-authoring` mentions `IncludeExternalTransports` only as a reason to
  raise the timeout. Neither says how to write a spec for a translation fed by a broker.
- **The new-project skill** names the connection string `Marten` and builds the maintenance database's connection
  string with `Replace("Database=myapp", "Database=postgres")`. SAMPLE-STANDARD wants the Aspire name `postgres`, and
  HotelManagement uses `NpgsqlConnectionStringBuilder`. The sample follows the repository. That skill also doesn't
  mention `WolverineFx.Bobcat.EventModel`. The from-conversation skill adds it only at its last step, but the
  definitions need it from the start.

## Smaller things

- `WolverineFx.Bobcat.EventModel` 7.1.1 brings `Bobcat.EventModel` 1.3.5, while the spec project is on Bobcat 1.4.0
  (pinned for the `[BobcatSpec(Rule = …)]` binding fix). No problem showed up.
- A csproj comment of my own that mentioned `--pending-specs` broke the build, because an XML comment can't contain
  `--`. It is the same trap as wolverine#6462, this time by hand.
- During a spec's `ResetAsync()`, Marten sometimes logs
  `fail: … Error trying to start subscription CartsWithProducts:All … OperationCanceledException`, when the reset
  pauses the coordinator while a shard is starting. It does no harm, because the next spec catches up, but it reads as
  an error in every failing spec's log.

## What worked

- The from-conversation skill's first rule, "never invent the domain", kept the model honest. Every gap in the book
  became a `.Question(…)` (20 of them) instead of a rule someone made up.
- Pending specs per slice and per refusal, filled in with the book's examples and claimed with
  `[BobcatSpec(Rule = "…")]`. `describe-event-model --specs` reports no unclaimed rule, no incomplete information
  and no pending specification. The only hotspots are the 20 questions and the two trigger disagreements above.
- Once a slice was green, renaming the generated spec methods to behaviour names cost nothing. `[BobcatFeature]` and
  the slice bindings stayed.
