# GreeterCodeFirstGrpc

A code-first gRPC service (protobuf-net.Grpc) whose implementation Wolverine **generates**. There's no `.proto`
file and no service class: the server has a `[ServiceContract]` interface, a registration line naming it, and
plain Wolverine handlers. It covers all three shapes the generated implementation supports: unary, server
streaming and client streaming.

It goes with the [gRPC samples](https://wolverine.netlify.app/guide/grpc/samples#greetercodefirstgrpc) and
[Code-First and Proto-First Contracts](https://wolverine.netlify.app/guide/grpc/contracts#registering-a-contract-without-the-attribute)
pages of the Wolverine docs.

## Packages and versions

| Package | Version | Used by |
|---------|---------|---------|
| WolverineFx.Grpc | 7.0.0-rc.6 | Server |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.6 | Server |
| protobuf-net.Grpc | 1.2.2 | Messages, Client |
| Grpc.Net.Client | 2.76.0 | Client, tests |
| Alba | 9.0.0 | tests |
| xunit.v3 | 4.0.4 | tests |

All versions are set in [Directory.Build.props](Directory.Build.props). The sample targets `net10.0`.

## Running it

No docker-compose services are needed. Use two terminals, both in this folder.

```bash
# terminal 1: the server, on plain HTTP/2 at http://localhost:5008
dotnet run --project Server

# terminal 2: the client
dotnet run --project Client
```

The client prints:

```
Greet       -> Hello, Erik!
StreamGreetings ->
  Hello, Erik [1 of 5]
  Hello, Erik [2 of 5]
  Hello, Erik [3 of 5]
  Hello, Erik [4 of 5]
  Hello, Erik [5 of 5]
CollectGreetings -> Hello, Erik & Ripley & Newt (3 greetings)
```

`dotnet run --project Client -- http://some-host:port` points the client somewhere else. The server's address
is in `Server/appsettings.json`, under `Kestrel`.

## Testing it

```bash
dotnet test --solution GreeterCodeFirstGrpc.slnx
```

The tests run the server in process on ASP.NET Core's TestServer and call it through a real `GrpcChannel` and
the same `CreateGrpcService<IGreeterCodeFirstService>()` proxy the client uses: the unary call, the server
stream, and the client stream (with names and with none).

## Walkthrough

1. [Messages/IGreeterCodeFirstService.cs](Messages/IGreeterCodeFirstService.cs): the contract and its
   `[ProtoContract]` messages. It carries only `[ServiceContract]`, so the Messages project references
   `protobuf-net.Grpc` and nothing from Wolverine, and neither does any client that binds it.
2. [Server/Program.cs](Server/Program.cs): `AddCodeFirstGrpc()` plus
   `AddWolverineGrpc(grpc => grpc.IncludeCodeFirstContract<IGreeterCodeFirstService>())`. That one call is how
   Wolverine knows to generate `GreeterCodeFirstServiceGrpcHandler` at startup and map it.
3. [Server/GreeterHandler.cs](Server/GreeterHandler.cs): three ordinary handlers. The unary one returns its
   reply, the server-streaming one returns `IAsyncEnumerable<GreetReply>`, and the client-streaming one takes
   `IAsyncEnumerable<GreetRequest>` and folds it into one `GreetingSummary`.
4. [Client/Program.cs](Client/Program.cs): `channel.CreateGrpcService<IGreeterCodeFirstService>()` and the
   three calls. Client streaming is just handing the proxy an `IAsyncEnumerable`.
5. [GreeterCodeFirstGrpc.Tests/AppFixture.cs](GreeterCodeFirstGrpc.Tests/AppFixture.cs): how to open a gRPC
   channel to a TestServer, `GrpcChannel.ForAddress(..., new GrpcChannelOptions { HttpHandler = Server.CreateHandler() })`.

Putting `[WolverineGrpcService]` on the interface does the same as `IncludeCodeFirstContract<T>()`, at the
cost of a WolverineFx.Grpc reference from the contracts project.

## Where it came from

Moved from [`src/Samples/GreeterCodeFirstGrpc`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/GreeterCodeFirstGrpc)
in JasperFx/wolverine. What changed on the way: WolverineFx 7 packages from nuget.org in place of project
references, the HTTP/2 endpoint moved from code into `appsettings.json`, the `Http2UnencryptedSupport` switch
(not needed since .NET 5) dropped from the client, and tests added.
