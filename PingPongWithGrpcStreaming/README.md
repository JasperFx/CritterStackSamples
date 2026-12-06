# PingPongWithGrpcStreaming

The server-streaming version of [PingPongWithGrpc](../PingPongWithGrpc/). The contract returns
`IAsyncEnumerable<PongReply>`, which protobuf-net.Grpc treats as a server stream; the Wolverine handler yields one
`PongReply` at a time, and the gRPC service forwards with `IMessageBus.StreamAsync<T>()`. No
`IServerStreamWriter<T>` anywhere.

It goes with the [gRPC samples](https://wolverine.netlify.app/guide/grpc/samples#pingpongwithgrpcstreaming) and
[Streaming](https://wolverine.netlify.app/guide/grpc/streaming) pages of the Wolverine docs.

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
# terminal 1: the Ponger, on plain HTTP/2 at http://localhost:5002
dotnet run --project Ponger

# terminal 2: the Pinger, which asks for a stream of 5 pongs every 3 seconds until Ctrl+C
dotnet run --project Pinger
```

The Pinger prints:

```
Requesting a stream of 5 pongs every 3 seconds. Ctrl+C to exit.
-- round 0 --
  <- round-0:0 (handled count: 1)
  <- round-0:1 (handled count: 2)
  <- round-0:2 (handled count: 3)
  <- round-0:3 (handled count: 4)
  <- round-0:4 (handled count: 5)
-- round 1 --
  <- round-1:0 (handled count: 6)
  ...
```

The handled count keeps climbing across rounds: each item is produced by the handler as it's streamed, not
batched up first.

## Testing it

```bash
dotnet test --solution PingPongWithGrpcStreaming.slnx
```

The tests run the Ponger in process on ASP.NET Core's TestServer and read the stream through a real
`GrpcChannel`: every item in order, an empty stream, a client that cancels part way (it gets
`StatusCode.Cancelled`), and the same handler streamed in process with
`IMessageBus.StreamAsync<T>()`, no gRPC involved.

## Walkthrough

1. [Messages/IPingStreamService.cs](Messages/IPingStreamService.cs): the contract. An `IAsyncEnumerable<T>`
   return is the code-first spelling of `returns (stream PongReply)`.
2. [Ponger/PingStreamHandler.cs](Ponger/PingStreamHandler.cs): an `async IAsyncEnumerable<PongReply>` handler
   with `[EnumeratorCancellation]` on its token, so a client that hangs up stops the loop.
3. [Ponger/PingStreamGrpcService.cs](Ponger/PingStreamGrpcService.cs): the one-line forward,
   `Bus.StreamAsync<PongReply>(request, context.CancellationToken)`.
4. [Pinger/Program.cs](Pinger/Program.cs): `await foreach` over the proxy's stream.

## Where it came from

Moved from [`src/Samples/PingPongWithGrpcStreaming`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/PingPongWithGrpcStreaming)
in JasperFx/wolverine. What changed on the way: WolverineFx 7 packages from nuget.org in place of project
references, a primary constructor on the service, the HTTP/2 endpoint moved into `appsettings.json`, a clean
Ctrl+C in the Pinger, the `Http2UnencryptedSupport` switch dropped, and tests added.
