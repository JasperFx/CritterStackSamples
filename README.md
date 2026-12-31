# CritterStackSamples

Sample projects using the "Critter Stack" tools ([Marten](https://martendb.io) and [Wolverine](https://wolverinefx.net)) and related [JasperFx](https://github.com/jasperfx) projects.

Every sample is held to [the Critter Stack sample standard](SAMPLE-STANDARD.md): Wolverine 7 idioms, tests that
pass, `dotnet run` working out of the box, and a README that walks through it.

## Prerequisites

Most samples require PostgreSQL. Start it with Docker Compose:

```bash
docker compose up -d
```

This starts PostgreSQL on **port 5433** (mapped from container port 5432). Each sample creates its own database automatically via Marten's schema management.

Samples that use a message broker or SQL Server start it by name, on the same ports as Wolverine's own
test infrastructure; each sample's README says which:

```bash
docker compose up -d rabbitmq     # or sqlserver, kafka, pulsar, localstack, gcp-pubsub
```

To stop:
```bash
docker compose down
```

## Samples

| Sample | Original Project | Description | Patterns |
|--------|-----------------|-------------|----------|
| [CritterCrush](CritterCrush/) | [Powerworks-Global/K9DatingApp](https://github.com/Powerworks-Global/K9DatingApp) | Two chapters of the K9CRUSH board, generated and built with the spec-driven loop | `bobcat import-event-model` with strong-typed ids, `wolverine write-specs` and `wolverine scaffold`, Bobcat specs over Wolverine.HTTP, event-forwarded automation, async multi-stream projections |
| [CqrsMinimalApi](CqrsMinimalApi/) | [matjazbravc/CQRS.MinimalAPI.Demo](https://github.com/matjazbravc/CQRS.MinimalAPI.Demo) | Student CRUD — simplest MediatR → Wolverine port | Wolverine.HTTP, Marten documents, `[Entity]`, Alba tests |
| [CleanArchitectureTodos](CleanArchitectureTodos/) | [jasontaylordev/CleanArchitecture](https://github.com/jasontaylordev/CleanArchitecture) | Todo lists — Clean Architecture unraveling (67 files → 11) | FluentValidation middleware, `ValidateAsync`, one-file-per-request layout |
| [DocumentIndexing](DocumentIndexing/) | Original | Orders stored as JSON documents in Marten and in Polecat, with the SQL and query plan printed for each index | Computed, multi-property, unique, partial and covering indexes, GIN and GiST, child collection containment and JSONPath, `ToCommand()` / `ExplainAsync()`, index migrations |
| [OutboxDemo](OutboxDemo/) | [MassTransit/Sample-Outbox](https://github.com/MassTransit/Sample-Outbox) | Registration workflow with transactional outbox and Saga | Marten outbox, Wolverine Saga, cascading messages, `Results.NoContent()` |
| [EcommerceMicroservices](EcommerceMicroservices/) | [aspnetrun/run-aspnetcore-microservices](https://github.com/aspnetrun/run-aspnetcore-microservices) | E-commerce with 4 services communicating via RabbitMQ | Wolverine RabbitMQ transport, per-service databases, `[Entity]` |
| [EcommerceModularMonolith](EcommerceModularMonolith/) | Same as above | Same domain collapsed into one app with durable local queues | Schema-per-module, durable local queues, same handler code as microservices |
| [MeetingGroupMonolith](MeetingGroupMonolith/) | [kgrzybek/modular-monolith-with-ddd](https://github.com/kgrzybek/modular-monolith-with-ddd) | Meeting group scheduling — 5 modules with event sourcing | Marten event store (Payments), durable local queues, inter-module events |
| [PaymentsMonolith](PaymentsMonolith/) | [devmentors/Inflow](https://github.com/devmentors/Inflow) | Virtual payments — 4 modules (Users, Customers, Wallets, Payments) | Schema-per-module, cascading events across modules, `ValidateAsync` |
| [BookingMonolith](BookingMonolith/) | [meysamhadeli/booking-modular-monolith](https://github.com/meysamhadeli/booking-modular-monolith) | Travel booking — replaces EventStoreDB + MongoDB with Marten | Marten event store, inline snapshots, multiple `[Entity]` batch loading |
| [BankAccountES](BankAccountES/) | Inspired by [andreschaffer/event-sourcing-cqrs-examples](https://github.com/andreschaffer/event-sourcing-cqrs-examples) | Bank accounts — pure Marten event sourcing from scratch | `[AggregateHandler]`, `[WriteAggregate]`, inline projections, `Validate` against aggregate state |
| [LibraryQuickstart](LibraryQuickstart/) | [Cratis Chronicle quickstart](https://blog.cratis.io/blog/event-sourcing-in-dotnet-with-chronicle/) | Library books — Chronicle's "zero to first projection" quickstart rebuilt on Marten, then Wolverine | `Evolve()` read models, inline snapshots, `ISubscription`, `[Aggregate]` + `Validate`, fast event forwarding, Testcontainers |
| [LoanUnderwriting](LoanUnderwriting/) | Original | Loan underwriting rules as a pure function, tested with a decision table | Bobcat `TableRunner` decision table with `out` parameter output columns, `[BobcatTheory]` + `[BobcatExamples]` for one specification per row, no database or host needed |
| [BddToolsToBobcat](BddToolsToBobcat/) | [Reqnroll](https://github.com/reqnroll/Sample-ReqOverflow), [Gauge](https://github.com/getgauge-examples/csharp-selenium) and [Cucumber](https://github.com/cucumber/cucumber-jvm-examples) samples (each credited in its README) | Ten scenarios from the samples of three BDD tools, rebuilt as Bobcat specifications with a line count for each. No database | `[BobcatSpec]`, step helpers and nested steps, `[BobcatTheory]` / `[BobcatExamples]`, `Rule`, `StepTable`, set verification, Alba |
| [FitnessStudioDcb](FitnessStudioDcb/) | Original | Booking spots in fitness classes with a Dynamic Consistency Boundary: one decision over a class's capacity and a member's booking limit, which no single stream holds | Tag types, `[DcbTag]`, typed and untyped `TagWith` rules, explicit `WithTag`, `[DcbModel]` over `EventTagQuery`, `[BoundaryAggregate]`, `DcbConcurrencyException` retried or answered 409, `IdentityFromTag` projection and rebuild, `QueryByTagsAsync`/`AggregateByTagsAsync`, Bobcat DCB specs |
| [HotelManagement](HotelManagement/) | [Howard Dierking's hotel Event Model](https://github.com/howarddierking/mermaid-event-model) (`blueprint_dsl_dcb`); an independent implementation of the model he also built in [Java and AxonIQ](https://github.com/howarddierking/hotelmgmt-java) | A hotel from registration to the emailed folio, every decision a Dynamic Consistency Boundary, built spec-first from the model's 141 examples with the Critter Stack AI skills | Event Model declared in code (`EventModelDefinition`, DCB `Decides`/`ByTag`), `wolverine scaffold`, strong-typed `[DcbTag]` members, a stream-identity tag (`AsStreamIdentity`), `[DcbModel]` over `EventTagQuery` boundaries narrowed with `AndEventsOfType`, `OnCommitFailed`, `SingleTagProjection`, event-forwarded automations, a scheduled timer per stay, raw JSON in and out over Kafka, 175 Bobcat specs |
| [ShoppingCart](ShoppingCart/) | Martin Dilger's book *Understanding Eventsourcing* (2024); an independent implementation of the cart he builds in [Kotlin and Axon](https://github.com/dilgerma/eventsourcing-book) | The book's shopping cart: items added, removed and cleared, stock and price reports from outside systems over Kafka, and a submitted cart published to an order system. Modeled in a conversation with the book as the stakeholder, then built spec-first with the Critter Stack AI skills | All four Event Modeling patterns, `EventModelDefinition` per chapter with rules, refusals and open questions, Bobcat specs claiming rules, live, async and inline views, `StreamAggregate`/`StreamOne` GETs, Kafka translations (`ReceiveRawJson`, `ExternalSystem`, `Storage.AppendEvents`), event-forwarded automations, an idempotent publish through the durable outbox (`PublishRawJson`), a `ConcurrencyException` retry policy |
| [NativeAotOrders](NativeAotOrders/) | New | A Wolverine.Http and Marten service published as a Native AOT binary, with a smoke script that publishes it and drives every endpoint | Native AOT, `TypeLoadMode.Static`, `codegen write`, source-generated `JsonSerializerContext`, `JasperFx.SourceGenerator`, aggregate handler workflow, durable local queue |
| [ServerlessWithOutbox](ServerlessWithOutbox/) | New | Wolverine in `DurabilityMode.ServerlessWithOutbox` against the Pub/Sub emulator: inline send after commit, HTTP push delivery, and a durability pass triggered from outside, with a script that takes the broker down to show the outbox | `ServerlessWithOutbox`, `MapWolverineDurabilityEndpoints`, `MapPubsubPushReceiver`, `RunDurabilityPassAsync`, `storage flush`, transactional outbox |
| [MoreSpeakers](MoreSpeakers/) | [cwoodruff/morespeakers-com](https://github.com/cwoodruff/morespeakers-com) | Speaker mentorship platform — Marten as document DB | Nested collections, multiple `[Entity]` batch queries, mentorship lifecycle |
| [SagasVsDurableWorkflows](SagasVsDurableWorkflows/) | Temporal, Restate, Durable Functions and Dapr Workflow samples (each credited in its folder) | Eight durable workflow samples rebuilt as Wolverine sagas, with an [evaluation](SagasVsDurableWorkflows/EVALUATION.md) of where sagas hold up | `CompensatingSaga`, undo stack (`PushUndo`, `UndoSequentially`), `Compensate`, `RemoteFailure<T>`, `[TerminalFailure]`, `[DiscardIfSagaMissing]`, `[ReplacesEarlierTimeouts]`, event-sourced sagas, partitioned fan-in, Bobcat specs. Absorbs Wolverine's `SagaWorkflows` sample |

## Samples moved from Wolverine

Wolverine's own sample applications, moved here from
[JasperFx/wolverine `src/Samples`](https://github.com/JasperFx/wolverine/tree/main/src/Samples) and rewritten to
[the sample standard](SAMPLE-STANDARD.md) on the .NET 11 release train. Wolverine's docs link to them.
[sample-projects.md](sample-projects.md#7-samples-moved-from-wolverine) maps every old path to its new one.

| Sample | Description | Patterns |
|--------|-------------|----------|
| [OrderSagaSample](OrderSagaSample/) | The minimal Marten-backed saga from Wolverine's saga docs: start, complete, a one-minute timeout, `NotFound`, with HTTP endpoints to drive it | Saga, `TimeoutMessage`, `MarkCompleted`, `NotFound`, `[Entity]`/`[All]`, `PlayScheduledMessagesAsync` |
| [SagaFaults](SagaFaults/) | An order saga across two services that hears about failed steps through `Fault<T>`, then compensates them | `Fault<T>` back to the sender, `FaultTo` / `ReturnFaultToSender`, `Compensate`, `RemoteFailure<T>`, `RecordSagaHistory`, TCP transport, Bobcat specs |
| [EventSourcedSagas](EventSourcedSagas/) | An order-fulfillment process manager as an event-sourced saga, the same classes on Marten, Polecat and Fisher | `EventSourcedSaga`, events from `Start`/`Handle`/`Compensate`, `MarkCompleted`, `[ArchiveWhenCompleted]`, `Evolve()`, ancillary store, Bobcat specs |
| [ProcessManagerViaHandlers](ProcessManagerViaHandlers/) | An order-fulfillment process manager built from plain handlers over a Marten stream, no Saga class: three gates in any order, a payment timeout, cancellation | `[AggregateHandler]`, `MartenOps.StartStream`, `OutgoingMessages.Delay`, idempotency guards, Bobcat specs |
| [OrderManagement](OrderManagement/) | Two services over RabbitMQ: a retail client places orders by request/reply; an orders service records them event-sourced, and a saga approves or rejects each against the customer's credit | RabbitMQ request/reply, fanout exchanges, Saga, `[WriteAggregate]`, `(Events, OutgoingMessages)`, `[Entity]`, `IStorageAction` |
| [OptimizedArtifactWorkflowSample](OptimizedArtifactWorkflowSample/) | `CritterStackDefaults()` for generated code and schema: runtime codegen in Development, committed pre-generated code with no Roslyn and no auto-migration in Production, with tests proving each | `TypeLoadMode.Static`, `codegen write`, `AssertAllPreGeneratedTypesExist`, `AutoCreate.None`, Debug-only RuntimeCompilation |
| [Quickstart](Quickstart/) | The getting-started app: Wolverine.Http routes hand a command to a handler, which cascades an event to a second handler; in memory, no database | Wolverine.Http, `MapPostToWolverine`, cascading messages, method injection |
| [TodoWebService](TodoWebService/) | The Minimal API Todo tutorial as Wolverine.Http endpoints on Marten, with an outboxed event and an event stream started from an endpoint | Wolverine.Http, `[Entity]`, `IStorageAction`, `CreationResponse`, `Validate`/`ProblemDetails`, `MartenOps.StartStream`, Alba |
| [MultiTenantedTodoService](MultiTenantedTodoService/) | Marten database-per-tenant with Wolverine.Http tenant detection from the route, plus invoking and publishing messages for a tenant | Marten multi-tenancy, `TenantId.IsRouteArgumentNamed`, `InvokeForTenantAsync`, `DeliveryOptions.TenantId`, `[Entity]` |
| [WebApiWithMarten](WebApiWithMarten/) | Marten as Wolverine's outbox and inbox from every angle the docs show: transactional middleware, longhand `IMartenOutbox`, MVC controller, Minimal API and Wolverine.Http | Marten outbox/inbox, `[Transactional]`, `IMartenOutbox`, cascading messages, `DeliveryOptions`, durable local queue |
| [CQRSWithMarten](CQRSWithMarten/) | Marten event forwarding to Wolverine: an appended event published after commit to a durable local queue | `UseFastEventForwarding`, aggregate handler workflow over HTTP, `[Entity]`, `[WriteAggregate]` handler, tracked-session Alba tests |
| [EFCoreSample](EFCoreSample/) | Wolverine with EF Core and SQL Server | EF Core transactional middleware, DbContext outbox (handlers, Wolverine.Http, MVC `IDbContextOutbox`), EF Core saga, `IStorageAction`/`[Entity]`, initial data for tests |
| [ConjoinedMultiTenantedEfCore](ConjoinedMultiTenantedEfCore/) | Conjoined EF Core multi-tenancy: many tenants in one PostgreSQL database | `ITenanted` stamping and query filters, HTTP tenant detection, tenant-scoped cascaded handlers, cross-tenant write rejection, the `wolverine_tenants` registry |
| [IncidentService](IncidentService/) | The CQRS and event sourcing help desk service from Wolverine's tutorial | Aggregate handler workflow over HTTP (`[Aggregate]`, `[WriteAggregate]`, `[ReadAggregate]`), `Validate()` railway programming, scheduled messages, Alba and Bobcat specs |
| [PingPong](PingPong/) | Two processes exchange Ping/Pong over Wolverine's TCP transport (the ping-pong tutorial) | `ListenAtPort`/`ToPort`, `Respond.ToSender`, two hosts in one tracked session |
| [PingPongWithRabbitMq](PingPongWithRabbitMq/) | The same pair through RabbitMQ, with no shared messages assembly | `UseRabbitMqUsingNamedConnection`, `AutoProvision`, exchange binding, `[MessageIdentity]` |
| [WolverineChat](WolverineChat/) | Browser chat on the SignalR transport | `UseSignalR`/`UseAzureSignalR`, `WebSocketMessage`, `MapWolverineSignalRHub`, SignalR client transport tests on Kestrel |
| [InMemoryMediator](InMemoryMediator/) | Wolverine as a mediator (`InvokeAsync`) and as a command bus (`PublishAsync`) over EF Core and SQL Server, next to a hand-written controller. Absorbs Wolverine's `CommandBus` sample | EF Core storage actions, `AutoApplyTransactions`, `IDbContextOutbox`, durable local queues, `[StickyHandler]`, `[RetryNow]` |
| [Middleware](Middleware/) | Custom middleware that loads an account by message type (the middleware tutorial) | `Policies.ForMessagesOfType<T>().AddMiddleware`, `HandlerContinuation`, FluentValidation, `TestMessageContext`, `[DeliverWithin]`, Marten |
| [FaultEventsAndEncryption](FaultEventsAndEncryption/) | `Fault<T>` events and AES-256-GCM message encryption over TCP. Merges Wolverine's `FaultEventsDemo` and `EncryptionDemo` | `PublishFaultEvents`, `DoNotPublishFault`, `Encrypt()`, `RequireEncryption()` |
| [GreeterCodeFirstGrpc](GreeterCodeFirstGrpc/) | Code-first gRPC service whose implementation Wolverine generates from a `[ServiceContract]` interface: unary, server and client streaming | `IncludeCodeFirstContract<T>()`, plain handlers, no Wolverine reference in the contracts project |
| [GreeterProtoFirstGrpc](GreeterProtoFirstGrpc/) | Proto-first gRPC with Wolverine generating the service from an abstract stub, plus exception to status-code mapping | `[WolverineGrpcService]` over `Greeter.GreeterBase`, AIP-193 mapping |
| [GreeterWithGrpcErrors](GreeterWithGrpcErrors/) | Rich gRPC error details, the gRPC counterpart to ProblemDetails | FluentValidation to `google.rpc.BadRequest`, `MapException` to `PreconditionFailure`, `WolverineFx.FluentValidation.Grpc` |
| [PingPongWithGrpc](PingPongWithGrpc/) | The smallest Wolverine gRPC service: one code-first unary RPC forwarded to a plain handler | `WolverineGrpcServiceBase`, `Bus.InvokeAsync<T>` |
| [PingPongWithGrpcStreaming](PingPongWithGrpcStreaming/) | Server-streaming gRPC from a handler that returns `IAsyncEnumerable<T>` | `Bus.StreamAsync<T>`, `[EnumeratorCancellation]` |
| [RacerWithGrpc](RacerWithGrpc/) | Bidirectional gRPC streaming, one Wolverine stream per incoming message | bidi bridge over `IMessageBus.StreamAsync<T>`, streaming handler |
| [ProgressTrackerWithGrpc](ProgressTrackerWithGrpc/) | A job-progress server stream with the client cancelling mid-stream, on a generated implementation | `IncludeCodeFirstContract<T>()`, cancellation reaching the handler |
| [OrderChainWithGrpc](OrderChainWithGrpc/) | Two Wolverine services chained over gRPC with a typed client injected into a handler | `AddWolverineGrpcClient<T>()`, correlation and tenant id propagation, typed-exception round trip |
| [AspireWithRabbitMq](AspireWithRabbitMq/) | Pinger and ponger services over RabbitMQ under an Aspire AppHost, with a hand-written service defaults project (absorbs Wolverine's `AspireServiceDefaults`) | `AddRabbitMQ`, `UseRabbitMqUsingNamedConnection`, `AutoProvision`, custom OpenTelemetry/health service defaults, `AlsoTrack` tests |
| [AspireWithKafka](AspireWithKafka/) | Publisher and consumer services over a Kafka topic under an Aspire AppHost | `AddKafka`/`WithKafkaUI`, `UseKafkaUsingNamedConnection`, `UseWolverineFromAspire`, `BeginAtEarliest`, `AlsoTrack` tests |
| [AspireWithLocalStack](AspireWithLocalStack/) | SQS and SNS through LocalStack, started by Wolverine's own Aspire resource | `AddLocalStack`, `UseAmazonSqs/SnsTransportUsingNamedConnection`, `UseWolverineFromAspire`, Wolverine.Http |
| [AspireWithPubsub](AspireWithPubsub/) | GCP Pub/Sub through the emulator, started by Wolverine's own Aspire resource | `AddPubsubEmulator`, `UsePubsubUsingNamedConnection`, `UseWolverineFromAspire`, Wolverine.Http cascading messages |
| [AspireWithPulsar](AspireWithPulsar/) | A standalone Pulsar broker, started by Wolverine's own Aspire resource | `AddPulsar`, `UsePulsarUsingNamedConnection`, `BeginAtEarliest`, `UseWolverineFromAspire` |

## Common Patterns Across Samples

- **`IntegrateWithWolverine()` + `AutoApplyTransactions()`** — canonical Marten + Wolverine setup in every sample
- **`AddWolverineHttp()`** — required for Wolverine.HTTP endpoints
- **`[Entity]`** — declarative entity loading (Marten documents, event-sourced snapshots)
- **`[WriteAggregate]` + `IEventStream<T>`** — event-sourced aggregate mutations
- **`ValidateAsync` / `Validate`** — sad-path validation separated from happy-path handlers
- **`Results.NoContent()`** — preferred over `[EmptyResponse]` for 204 responses with cascading messages
- **FluentValidation** — `UseFluentValidationProblemDetailMiddleware()` in `MapWolverineEndpoints()`
- **Alba + Shouldly** — integration tests with `CleanAllMartenDataAsync()` for test isolation

## Running

Each sample has its own `.sln` file and `Tests/` subfolder. Requires PostgreSQL:

```bash
cd BankAccountES
dotnet test
```
