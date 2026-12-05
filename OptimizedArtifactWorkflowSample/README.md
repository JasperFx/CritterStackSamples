# Optimized Artifact Workflow

How a Critter Stack application treats its two kinds of "artifacts", the generated code that calls your handlers and
endpoints and the database schema, differently in Development and in Production, configured once with
`CritterStackDefaults()`:

| | Development | Production (any other environment) |
|---|---|---|
| Handler and endpoint code | generated and compiled in memory the first time it is needed (`TypeLoadMode.Dynamic`) | loaded from `Internal/Generated`, written ahead of time by `dotnet run -- codegen write` (`TypeLoadMode.Static`), and checked at startup |
| Database schema | created or updated as the application starts | left alone: a deployment step applies it |
| `WolverineFx.RuntimeCompilation` (Roslyn) | referenced (Debug builds) | not in a Release build at all |

This goes with the [Working with Code Generation](https://wolverinefx.net/guide/codegen.html) guide, in particular
its "Optimized Workflow" and "Dropping Roslyn from the production image" sections. Wolverine 7 already uses the
Production column for its own code by default; the sample spells all of it out so it reads as one decision.
[CqrsMinimalApi](../CqrsMinimalApi/) takes the same idea on to a Dockerfile and a Roslyn-free publish.

## Packages and versions

| Package | Version |
|---------|---------|
| WolverineFx.Http.Marten (brings WolverineFx, WolverineFx.Http, WolverineFx.Marten and Marten) | 7.0.0-rc.5 |
| WolverineFx.RuntimeCompilation (Debug builds only) | 7.0.0-rc.5 |
| Alba (tests) | 9.0.0 |
| xunit.v3 (tests) | 4.0.4 |

Everything targets `net10.0`, set once in [Directory.Build.props](Directory.Build.props).

## Running it

It needs PostgreSQL only. From the root of this repository:

```bash
docker compose up -d
cd OptimizedArtifactWorkflowSample/OptimizedArtifactWorkflowSample
dotnet run
```

That is the Development profile: it creates the `optimized_artifact_workflow_sample` database and every table it
needs, and listens on `http://localhost:5254`.

```bash
curl -X POST http://localhost:5254/messages/42   # publishes a TrackedMessage to a durable local queue
curl http://localhost:5254/messages               # what the handler stored
```

Now stop it and run it the way production would:

```bash
dotnet run --launch-profile Production
```

The log says `The Wolverine code generation mode is Static with pre-generated types being loaded from
OptimizedArtifactWorkflowSample` and `Using pre-generated Wolverine HandlerRegistry`, and nothing touches the schema.
Production assumes the schema is already there, so on a fresh machine run the Development profile once first, or
apply the schema the way a deployment would:

```bash
dotnet run --launch-profile Production -- resources setup
```

That builds Marten's and Wolverine's tables, which is why `Program.cs` registers every document type with
`opts.Schema.For<T>()`: Production never creates a table on first use. It doesn't create the database itself, though
`CreateDatabasesForTenants()` is configured: only the running application does that today
([JasperFx/marten#6229](https://github.com/JasperFx/marten/issues/6229)), so create the database first
(`docker compose exec postgresql createdb -U postgres optimized_artifact_workflow_sample`) or run the Development
profile once.

### Changing a handler or an endpoint

The pre-generated code is committed, in [Internal/Generated](OptimizedArtifactWorkflowSample/Internal/Generated/).
After changing a handler's or an endpoint's signature, or its middleware, write it again:

```bash
dotnet run -- codegen write
```

If you forget, the Production profile refuses to start with a `MissingPreBuiltTypesException` that names every missing
type (`AssertAllPreGeneratedTypesExist`). That is the point: it fails at startup, not on the first message.

## Testing it

From this folder, whose `global.json` puts `dotnet test` on Microsoft.Testing.Platform:

```bash
dotnet test --solution OptimizedArtifactWorkflowSample.slnx
```

[CodeGenerationTests.cs](OptimizedArtifactWorkflowSample.Tests/CodeGenerationTests.cs) boots the real application
twice through Alba, once per environment, and proves the table above:

- in Development, the handler for `TrackedMessage` was compiled at runtime (its type isn't in the application
  assembly) and Marten creates the schema;
- in Production, the handler is the `Internal.Generated.WolverineHandlers` type from the application assembly, the
  host started with `AssertAllPreGeneratedTypesExist` on (so nothing was missing), and Marten leaves the schema alone;
- in both, an HTTP request publishes a message that is handled and stored, inside a tracked session.

The Production fixture first starts the application in Development to build the schema, standing in for the
deployment step.

## Walkthrough

1. [Program.cs](OptimizedArtifactWorkflowSample/Program.cs): the `CritterStackDefaults()` block is the whole idea.
   `ApplyAllDatabaseChangesOnStartup()` is only called in Development, and every document type is registered so a
   deployment step can build the whole schema.
2. [OptimizedArtifactWorkflowSample.csproj](OptimizedArtifactWorkflowSample/OptimizedArtifactWorkflowSample.csproj):
   `WolverineFx.RuntimeCompilation` only in Debug, and `Internal/Generated` excluded from `dotnet watch`.
3. [TrackedMessages.cs](OptimizedArtifactWorkflowSample/TrackedMessages.cs): one message handler and two endpoints,
   enough to have generated code of both kinds.
4. [Internal/Generated/WolverineHandlers](OptimizedArtifactWorkflowSample/Internal/Generated/WolverineHandlers/): what
   `codegen write` produced, including the handler and endpoint registries that let a Static application skip the
   assembly scan.

## Where it came from

Moved from [`src/Samples/OptimizedArtifactWorkflowSample`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/OptimizedArtifactWorkflowSample)
in JasperFx/wolverine. The `CritterStackDefaults()` settings are the same. The background service that published a
message every half second became an HTTP endpoint, the handler stores what it receives with `Storage.Insert()`, the
Production profile is a launch profile instead of an edit to `launchSettings.json`, the runtime compiler is Debug-only,
and the tests prove each setting instead of leaving it to the console output.
