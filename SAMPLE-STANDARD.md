# The Critter Stack sample standard

What a sample in this repository looks like, from the .NET 11 release train on
([#39](https://github.com/JasperFx/CritterStackSamples/issues/39)). Every sample that moves here from
`JasperFx/wolverine/src/Samples`, and every new sample, is held to it. Older samples are brought up to it
when somebody next touches them.

A sample is read far more often than it is run, and copied more often still. So it shows the way we'd
write the code today, it runs the first time somebody tries it, and its tests prove that what the README
says is true.

## 1. Layout

One folder per sample at the root of the repository, named after the sample:

```
OrderSagaSample/
  README.md                     the walkthrough (section 6)
  OrderSagaSample.slnx          every project in the sample
  Directory.Build.props         target framework and package versions, in one place
  global.json                   puts `dotnet test` on Microsoft.Testing.Platform
  OrderSagaSample/              the application
    Program.cs
    appsettings.json
    Properties/launchSettings.json
    Orders/...                  feature folders: a message, its handler and its endpoint together
  OrderSagaSample.Tests/        Alba and tracked-session tests (or OrderSagaSample.Specs for Bobcat)
  AppHost/                      only when the sample uses .NET Aspire
```

A sample with several services (a sender and a receiver, say) has one project per service beside each
other, plus a shared messages project when they share types.

Samples are independent: no project references between sample folders, and no shared build files at
the repository root. Somebody can copy one folder out and it still builds.

## 2. Packages and target framework

- **`net10.0`.** The Critter Stack's .NET 11 line ships `net10.0;net11.0`, and net10.0 is what everybody
  can run today.
- **Published packages from nuget.org only.** No local feeds, no `nuget.config` pointing at a pack folder.
- **One version per family, set once** in the sample's `Directory.Build.props`. Every `WolverineFx.*`
  package uses the same version; mixing them fails at restore or at runtime.

| Family | Version today | Property |
|--------|---------------|----------|
| WolverineFx.* | 7.0.1 | `$(WolverineVersion)` |
| Marten | 10.0.1 | `$(MartenVersion)` |
| Polecat | 6.0.0 | `$(PolecatVersion)` |
| Fisher | 2.0.0 | `$(FisherVersion)` |
| Bobcat, Bobcat.Xunit, Bobcat.Generators | 1.4.0 (WolverineFx.Bobcat 7.0.1 brings 1.3.5) | `$(BobcatVersion)` |
| Alba | 9.0.0 | `$(AlbaVersion)` |
| xunit.v3 | 4.0.4 | |
| Aspire.Hosting.* | 13.6.5 | |

Prefer the package that brings the rest in: `WolverineFx.Http.Marten` brings `WolverineFx.Http`,
`WolverineFx.Marten`, `WolverineFx` and Marten, so a sample that uses all of them references only it.
Reference Marten, Polecat or Fisher directly only to pin a newer store than the one Wolverine depends on.

```xml
<!-- Directory.Build.props -->
<Project>
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <WolverineVersion>7.0.1</WolverineVersion>
    <AlbaVersion>9.0.0</AlbaVersion>
  </PropertyGroup>
</Project>
```

```xml
<!-- the application -->
<Project Sdk="Microsoft.NET.Sdk.Web">
  <ItemGroup>
    <PackageReference Include="WolverineFx.Http.Marten" Version="$(WolverineVersion)" />
    <!-- Wolverine 7 moved the runtime (Roslyn) compiler out of the core package. A production
         image would reference this in Debug only and ship pre-generated code instead -->
    <PackageReference Include="WolverineFx.RuntimeCompilation" Version="$(WolverineVersion)" />
  </ItemGroup>
</Project>
```

## 3. Wolverine 7 idioms

The code reads the way the Wolverine 7 docs and the Critter Stack AI skills say to write it today.

- **Pure handlers.** A handler takes the message and the state it decides on, and returns what should
  happen: events, cascading messages, side effects, an HTTP response. It doesn't inject
  `IDocumentSession`, `DbContext` or `IMessageBus` to do what a return value can do. Return cascading
  messages rather than calling `IMessageBus.PublishAsync()`, unless injecting the bus genuinely reads
  better (fan-out in a loop of unknown size, or a sample about the bus itself).
- **Declarative persistence.** Load by id with `[Entity]` (and `[All]`, `[FirstOrDefault]`,
  `[Queryable]` for what `[Entity]` can't express); write by returning `IStorageAction<T>`
  (`Storage.Insert`, `Storage.Update`, `Storage.Delete`, `Storage.Store`) or `UnitOfWork<T>`.
  `opts.Policies.AutoApplyTransactions()` is on, so no handler calls `SaveChangesAsync()`.
- **The aggregate handler workflow** for event sourcing: `[WriteAggregate]` / `[ReadAggregate]` (or
  `[Aggregate]` on HTTP), events returned from the handler, `MartenOps.StartStream<T>()` (or the
  store-neutral equivalent) to start a stream, `Validate` / `Before` methods for the sad path.
- **Wolverine.Http endpoints** (`[WolverineGet]`, `[WolverinePost]`, ...) for HTTP, not MVC controllers or
  Minimal API lambdas, unless the sample is about using Wolverine from those. `CreationResponse<T>` and
  `ProblemDetails` for the usual responses.
- **Sagas** use the `Start` / `Handle` / `NotFound` conventions, `TimeoutMessage` for timeouts and
  `MarkCompleted()` when they're done.
- **Feature folders.** A message, its handler and its endpoint live in one file or one folder, not in
  `Commands/`, `Handlers/` and `Controllers/` layers.
- **No repositories over Marten, Polecat or EF Core.** The store is the repository.

## 4. Running it

- **Infrastructure comes from the repository's [docker-compose.yml](docker-compose.yml)**, which uses the
  same ports as Wolverine's own: PostgreSQL 5433, SQL Server 1434, RabbitMQ 5672, Kafka 9092, Pulsar 6650,
  LocalStack 4566, the Pub/Sub emulator 8085. `docker compose up -d` starts PostgreSQL; a broker starts by
  name (`docker compose up -d rabbitmq`). A sample about .NET Aspire runs its infrastructure from its
  AppHost instead.
- **Each sample has its own database** (`Database=order_saga_sample`) and creates it on startup, so
  `docker compose up -d` is the whole setup. With Marten that is `CreateDatabasesForTenants(...)` plus
  `ApplyAllDatabaseChangesOnStartup()`; with plain Wolverine persistence it is
  `opts.Services.AddResourceSetupOnStartup()`.
- **`dotnet run` works out of the box.** Every runnable project has a `Properties/launchSettings.json`
  whose first profile sets `ASPNETCORE_ENVIRONMENT` (or `DOTNET_ENVIRONMENT` for a worker) to
  `Development`. Without it `dotnet run` starts in Production, where Wolverine 7 loads pre-generated
  code, and the first run fails with `MissingPreBuiltTypesException`.
- **`Program.cs` ends with `return await app.RunJasperFxCommands(args);`**, so `dotnet run -- describe`,
  `codegen write`, `db-apply` and the rest work, and with `public partial class Program;` for the tests.
- **Connection strings are in `appsettings.json`** under `ConnectionStrings`, in the Aspire naming
  (`ConnectionStrings:postgres`, `ConnectionStrings:rabbitmq`), so an AppHost or an environment variable
  can override them.
  A PostgreSQL sample that creates its own database builds the maintenance database's connection string
  with `NpgsqlConnectionStringBuilder` (`new NpgsqlConnectionStringBuilder(connectionString) { Database =
  "postgres" }.ConnectionString`), not by replacing text in the string.

## 5. Tests

Every sample has tests, and they pass. They are how a reader knows the sample still does what the
README says.

- **xUnit v3 4.x on Microsoft.Testing.Platform**, which the sample's `global.json` selects
  (`{ "test": { "runner": "Microsoft.Testing.Platform" } }`). The SDK reads `global.json` from the
  current directory, so run the tests **from the sample's folder**:
  `dotnet test --solution OrderSagaSample.slnx` or `dotnet test --project OrderSagaSample.Tests`. From the
  repository root, `--solution` fails with `MSB1001: Unknown switch`.
- **Alba scenarios for HTTP.** One `AlbaHost` per test collection, shared through a fixture, with
  `JasperFxEnvironment.AutoStartHost = true`.
- **Tracked sessions for messaging**: `InvokeMessageAndWaitAsync`, `SendMessageAndWaitAsync`, or
  `TrackActivity()...ExecuteAndWaitAsync(...)` around an Alba scenario, so a test waits for every cascaded
  message before it asserts. No `Task.Delay`.
- **Bobcat specifications where the sample is spec-shaped**: event-sourced slices, sagas with
  given/when/then behaviour, anything that reads naturally as Given events, When a command, Then events.
  `WolverineSpec` / `WolverineHttpSpec` from `WolverineFx.Bobcat`, on Bobcat `$(BobcatVersion)`.
- **Pure functions get plain unit tests** with no host at all.
- **A test cleans up after itself** (`CleanAllMartenDataAsync()`, `ResetAllMartenDataAsync()`, unique ids)
  instead of depending on run order.
- **Tests run against the docker-compose services.** A sample that needs a broker says so in its README,
  and its tests use the broker; a sample that doesn't need one turns external transports off in its
  fixture with `services.DisableAllExternalWolverineTransports()`.

## 6. The README

Every sample has a `README.md` that walks a reader through it. In this order:

1. **What it shows**, in two or three sentences, and which Wolverine docs page it goes with.
2. **Packages and versions** it targets: a short table, matching `Directory.Build.props`.
3. **Running it**: which docker-compose services, then `dotnet run` (and what to do once it's running:
   a URL, a curl command, what to watch in the log).
4. **Testing it**: the `dotnet test` command and what the tests cover.
5. **Walkthrough**: the files worth reading, in the order worth reading them, with a sentence on what each
   one shows.
6. **Where it came from**, for a sample moved from Wolverine: its old path in `JasperFx/wolverine`.

## 7. Documentation snippets

Wolverine's docs pull code from some samples through `#region sample_...` markers. A moved sample keeps
those regions, with the same names wherever the code still makes sense, so that the snippets can be moved
into Wolverine's `DocumentationSamples` and the docs page can link to the fuller sample here. A region
is never dropped silently: if the code it marked no longer exists, the sample's README says what replaced it.

## 8. The gate

There is no CI in this repository, by choice. A sample's gate is, on a machine with the docker-compose
services it needs:

```bash
cd OrderSagaSample
dotnet build OrderSagaSample.slnx
dotnet test --solution OrderSagaSample.slnx
```

Both green, with the sample's README instructions followed from a cold start (no database left over from
a previous run), before it is pushed.

## 9. Moving a Wolverine sample here

- **Rewrite it to this standard; don't copy it.** Keep what the sample demonstrates and its docs regions,
  and change everything else that a reader would now write differently.
- **Merge rather than duplicate.** When a sample here already shows the same thing, fold the moved
  sample's distinct parts (and its regions) into it, and record that in the batch issue.
- **Record the new path** in the batch issue and in [sample-projects.md](sample-projects.md), because the
  Wolverine docs link to it on github.com.
