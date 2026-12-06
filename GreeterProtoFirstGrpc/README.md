# GreeterProtoFirstGrpc

A proto-first gRPC service built on Wolverine. `greeter.proto` is the source of truth and Grpc.Tools generates
the server base class and the client from it. The whole service is one abstract class marked
`[WolverineGrpcService]`; Wolverine generates the concrete subclass at startup and forwards every RPC to plain
handlers. It covers unary, server-streaming and client-streaming RPCs, and how a .NET exception thrown in a
handler becomes a gRPC status code.

It goes with the [gRPC samples](https://wolverine.netlify.app/guide/grpc/samples#greeterprotofirstgrpc) and
[Error Handling](https://wolverine.netlify.app/guide/grpc/errors) pages of the Wolverine docs.

## Packages and versions

| Package | Version | Used by |
|---------|---------|---------|
| WolverineFx.Grpc | 7.0.0-rc.6 | Server (brings Grpc.AspNetCore) |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.6 | Server |
| Grpc.Tools, Grpc.Core.Api | 2.76.0 | Messages |
| Google.Protobuf | 3.31.1 | Messages |
| Grpc.Net.Client | 2.76.0 | Client, tests |
| Alba | 9.0.0 | tests |
| xunit.v3 | 4.0.4 | tests |

All versions are set in [Directory.Build.props](Directory.Build.props). The sample targets `net10.0`.

## Running it

No docker-compose services are needed. Use two terminals, both in this folder.

```bash
# terminal 1: the server, on plain HTTP/2 at http://localhost:5003
dotnet run --project Server

# terminal 2: the client
dotnet run --project Client
```

The client prints:

```
SayHello -> Hello, Erik
SayGoodbye -> Goodbye, Erik
StreamGreetings ->
  Hello, Erik [0]
  Hello, Erik [1]
  Hello, Erik [2]
  Hello, Erik [3]
  Hello, Erik [4]
CollectGreetings -> Hello, Erik & Ripley & Newt (3 greetings)
Fault('key') -> RpcException: NotFound (missing key)
```

The last line comes from a handler that throws `KeyNotFoundException`. Wolverine's exception interceptor maps it
to `StatusCode.NotFound` (Google AIP-193); no code translates between the two.

## Testing it

```bash
dotnet test --solution GreeterProtoFirstGrpc.slnx
```

The tests run the server in process on ASP.NET Core's TestServer and call it with the generated
`Greeter.GreeterClient` over a real `GrpcChannel`: both unary RPCs, the server stream, the client stream, and
a theory that walks every exception the `Fault` handler can throw to the status code the client sees.

## Walkthrough

1. [Messages/Protos/greeter.proto](Messages/Protos/greeter.proto): the service, and
   [Messages/Messages.csproj](Messages/Messages.csproj) with `GrpcServices="Both"`, so one shared project has
   the server base and the client.
2. [Server/GreeterGrpcService.cs](Server/GreeterGrpcService.cs): the entire service,
   `[WolverineGrpcService] public abstract class GreeterGrpcService : Greeter.GreeterBase;`.
3. [Server/GreeterHandler.cs](Server/GreeterHandler.cs): ordinary handlers, one per RPC, including the
   client-streaming one that takes `IAsyncEnumerable<HelloRequest>` and the `Fault` one that throws.
4. [Server/Program.cs](Server/Program.cs): `AddGrpc()` (the stock proto-first host), `AddWolverineGrpc()` and
   `MapWolverineGrpcServices()`.
5. [Client/Program.cs](Client/Program.cs): the generated client, with `RequestStream.WriteAsync` for the client
   stream and a `catch (RpcException)` for the fault.

## Where it came from

Moved from [`src/Samples/GreeterProtoFirstGrpc`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/GreeterProtoFirstGrpc)
in JasperFx/wolverine. What changed on the way: WolverineFx 7 packages from nuget.org in place of project
references, the HTTP/2 endpoint moved from code into `appsettings.json`, the `FaultExceptions` helper folded
into the `Fault` handler, the `Http2UnencryptedSupport` switch dropped from the client, and tests added.
