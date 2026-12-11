# NativeAotOrders

A Wolverine.Http and Marten service published as a **Native AOT** binary: event-sourced orders, an inline
snapshot, a `Validate` method, the aggregate handler workflow and a cascaded message on a durable local queue,
all running with no JIT and no Roslyn in the process. It goes with
[AOT Publishing](https://wolverinefx.net/guide/aot) in the Wolverine docs,
[Publishing Marten with Native AOT](https://martendb.io/configuration/aot-publishing) and
[Publishing AOT with JasperFx](https://shared-libs.jasperfx.net/codegen/aot).

The sample is small on purpose. What it proves is the recipe, and `aot-smoke.sh` proves it by publishing the
binary and driving every endpoint.

## Packages and versions

| Package | Version | Why |
|---|---|---|
| `WolverineFx.Http.Marten` | 7.0.0-rc.10 | Brings Wolverine.Http, Wolverine.Marten, Wolverine and Marten 10.0.0 |
| `JasperFx.SourceGenerator` | 3.24.1 | Compile time only: the JasperFx command line in the native binary |
| `WolverineFx.RuntimeCompilation` | 7.0.0-rc.10 | **Debug only**: Roslyn, for development and `codegen write` |
| Alba, xunit.v3 | 9.0.0, 4.0.4 | The tests |

`net10.0`.

## Running it

PostgreSQL from the repository's `docker-compose.yml` (`docker compose up -d`, port 5433). The sample creates
its own `native_aot_orders` database.

In development it is an ordinary application, compiled by the JIT, with handlers compiled at startup:

```bash
cd NativeAotOrders
dotnet run
```

```bash
curl -i -X POST http://localhost:5316/orders -H 'content-type: application/json' -d '{"customer":"Ada","total":42.5}'
curl -i -X POST http://localhost:5316/orders/<id>/ship
curl http://localhost:5316/orders/<id>
curl http://localhost:5316/shipments/<id>
```

As a native binary, from the sample's folder:

```bash
./aot-smoke.sh
```

which does these three things and then drives the endpoints:

```bash
(cd NativeAotOrders && dotnet run -- codegen write)                          # 1. pre-generate, with Roslyn
dotnet publish NativeAotOrders -c Release -r osx-arm64 -o publish            # 2. Native AOT (your RID here)
(cd publish && ./NativeAotOrders)                                            # 3. Production, Static mode
```

Native AOT needs the platform's native toolchain: Xcode command line tools on macOS, `clang` and `zlib1g-dev`
on Linux, the C++ build tools on Windows. The publish takes about a minute.

Measured on an Apple Silicon laptop: a 54 MB binary, and its first HTTP response about 0.3 seconds after the
process starts, on a fresh database that it creates and migrates on the way.

## Testing it

```bash
dotnet test --solution NativeAotOrders.slnx     # the behaviour, under the JIT, with Alba
./aot-smoke.sh                                  # the same behaviour, from the native binary
```

The Alba tests say what the application does. They cannot say that it survives a native publish, because a
test host is a JIT process. `aot-smoke.sh` is the half that can: it exits non-zero unless the native binary
places an order (201), ships it (202), refuses to ship it twice (409 with `ProblemDetails`), refuses an invalid
order (400 with the `Validate` messages), reads the order back shipped, and has stored the document the
cascaded message's handler writes.

## Walkthrough

1. **`NativeAotOrders.csproj`**. `IsAotCompatible` in every configuration, so the analyzers check this
   project's own code as it is written. `PublishAot` only in Release: set unconditionally, it also tells
   `dotnet run` that dynamic code is unsupported, and development stops working.
   `WolverineFx.RuntimeCompilation` only in Debug, so Roslyn never reaches the published binary.
2. **`Program.cs`**. An explicit `Main`, because the two suppressions for the JasperFx command line need a
   method to sit on. `CreateSlimBuilder`. `CritterStackDefaults` sets Development to `Dynamic` and Production
   to `Static` with `AssertAllPreGeneratedTypesExist`. Marten names every document and event type and uses
   `Snapshot<Order, Guid>`, the overload that names the identity type. `MapWolverineEndpoints()` comes before
   `RunJasperFxCommands`, or `codegen write` writes no endpoint code.
3. **`OrdersJsonContext.cs`**. One source-generated `JsonSerializerContext`, handed to three serializers:
   ASP.NET Core's (`ConfigureHttpJsonOptions`), Marten's (`UseSystemTextJsonForSerialization(configure:)`) and
   Wolverine's (`UseSystemTextJsonForSerialization(context)`). Read the comment on `string[]`.
4. **`Orders/`**. Nothing here knows about AOT. `PlaceOrder.cs` starts a stream, `ShipOrder.cs` is the
   aggregate handler workflow with a cascaded message, `Queries.cs` reads the snapshot and a document.
5. **`Internal/Generated/WolverineHandlers/`**. What `codegen write` wrote, committed. Look at
   `GeneratedHttpEndpointRegistry.cs`: the `HttpAotRoots` class beside the registry is what keeps the trimmer
   from removing the generated handlers, which nothing else references.

## What went wrong on the way, and what it looks like

- **A type missing from the JSON context fails at runtime, on the request that needs it.** The first native
  run answered 500 to an invalid order: `NotSupportedException: JsonTypeInfo metadata for type
  'System.String[]' was not provided`. `ProblemDetails.Extensions` is a dictionary of `object`, and the
  `errors` array a `Validate` method produces is a `string[]`. Nothing warned at publish. Every status code an
  endpoint can answer needs a request in the smoke script.
- **Forgetting `codegen write`** stops the application at startup with `MissingPreBuiltTypesException`,
  naming how many endpoint types it expected and the command to run. That is the failure you want.
- **The publish is not warning-free.** It reports about fifty `IL2026`, `IL2104`, `IL2111`, `IL3000` and
  `IL3053` warnings, every one from a library assembly (Marten, Weasel, JasperFx, Wolverine, their
  dependencies) or from Wolverine's generated rooting class, none from the sample's own code. They mark code
  paths the trimmer cannot prove safe, not paths this sample reaches. So this sample does not turn warnings
  into errors, and a clean publish is not the proof: the smoke run is.
- **`./NativeAotOrders describe`, `check-env` and `help` work from the native binary**, because of
  `JasperFx.SourceGenerator`. `codegen write` does not, and is not meant to: it needs Roslyn.

## When the code changes

Run `dotnet run -- codegen write` again and commit the result whenever a handler, an endpoint, a middleware or
a message type changes. A stale `Internal/Generated` folder fails at startup in Production, not at build.
