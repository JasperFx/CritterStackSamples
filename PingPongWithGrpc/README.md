# PingPongWithGrpc

The smallest Wolverine gRPC service: one code-first unary RPC. The `Pinger` (client) sends a `PingRequest`, the
`Ponger` (server) answers with a `PongReply`. The gRPC service is a one-line forward to the Wolverine bus, and
the work is in a plain handler that knows nothing about gRPC, the same handler you'd write for messaging or
HTTP.

It goes with the [gRPC samples](https://wolverine.netlify.app/guide/grpc/samples#pingpongwithgrpc) page of the
Wolverine docs.

## Packages and versions

| Package | Version | Used by |
|---------|---------|---------|
| WolverineFx.Grpc | 7.0.0-rc.6 | Ponger |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.6 | Ponger |
| protobuf-net.Grpc | 1.2.2 | Messages, Pinger |
| Grpc.Net.Client | 2.76.0 | Pinger, tests |
| Alba | 9.0.0 | tests |
| xunit.v3 | 4.0.4 | tests |

All versions are set in [Directory.Build.props](Directory.Build.props). The sample targets `net10.0`.

## Running it

No docker-compose services are needed. Use two terminals, both in this folder.

```bash
# terminal 1: the Ponger, on plain HTTP/2 at http://localhost:5001
dotnet run --project Ponger

# terminal 2: the Pinger, which pings once a second until Ctrl+C
dotnet run --project Pinger
```

The Pinger prints:

```
Pinging the Ponger every second. Ctrl+C to exit.
  <- ping 0 (handled count: 1)
  <- ping 1 (handled count: 2)
  <- ping 2 (handled count: 3)
  ...
```

The handled count comes from a singleton `PingTracker` on the server, which the handler bumps: it shows that
every RPC really runs the Wolverine handler. Start the Pinger first and it keeps trying until the Ponger is up.

## Testing it

```bash
dotnet test --solution PingPongWithGrpc.slnx
```

The tests run the Ponger in process on ASP.NET Core's TestServer and call it through a real `GrpcChannel` with
the same `CreateGrpcService<IPingService>()` proxy the Pinger uses. One wraps the call in a Wolverine tracked
session to show the `PingRequest` going through the handler pipeline like any other message, and one calls the
handler as a plain function, with no host at all.

## Walkthrough

1. [Messages/IPingService.cs](Messages/IPingService.cs): the `[ServiceContract]` interface and its messages,
   shared by both sides.
2. [Ponger/PingGrpcService.cs](Ponger/PingGrpcService.cs): `WolverineGrpcServiceBase` plus a one-line forward
   to `Bus.InvokeAsync<PongReply>()`. This is the pattern to copy for a hand-written code-first unary RPC.
3. [Ponger/PingHandler.cs](Ponger/PingHandler.cs): the handler.
4. [Ponger/Program.cs](Ponger/Program.cs): `AddCodeFirstGrpc()`, `AddWolverineGrpc()` and
   `MapWolverineGrpcServices()`, which finds `PingGrpcService` by its `GrpcService` suffix.
5. [Pinger/Program.cs](Pinger/Program.cs): `channel.CreateGrpcService<IPingService>()`, no generated stubs.

## Where it came from

Moved from [`src/Samples/PingPongWithGrpc`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/PingPongWithGrpc)
in JasperFx/wolverine. What changed on the way: WolverineFx 7 packages from nuget.org in place of project
references, a primary constructor on the service, the HTTP/2 endpoint moved into `appsettings.json`, a clean
Ctrl+C in the Pinger, the `Http2UnencryptedSupport` switch dropped, and tests added.
