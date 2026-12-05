# RacerWithGrpc

Bidirectional streaming with Wolverine. The client sends a continuous stream of speed updates for three racers;
for every update the server works out the standings and streams them back, one `RacePosition` per racer.

The service is written by hand, because Wolverine doesn't generate the bidirectional shape for code-first
contracts. It reads the client's stream and, for each update, calls `IMessageBus.StreamAsync<RacePosition>()` and
re-yields what the handler produces: one Wolverine stream per incoming message. (`IMessageBus.StreamAsync<TRequest,
TResponse>` takes an inbound stream too, but folds it into a single reply: that's client streaming, not bidi.)

It goes with the [gRPC samples](https://wolverine.netlify.app/guide/grpc/samples#racerwithgrpc) and
[Streaming](https://wolverine.netlify.app/guide/grpc/streaming#bidirectional-streaming) pages of the Wolverine
docs.

## Packages and versions

| Package | Version | Used by |
|---------|---------|---------|
| WolverineFx.Grpc | 7.0.0-rc.5 | RacerServer |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.5 | RacerServer |
| protobuf-net.Grpc | 1.2.2 | RacerContracts, RacerClient |
| Grpc.Net.Client | 2.76.0 | RacerClient, tests |
| Alba | 9.0.0 | tests |
| xunit.v3 | 4.0.4 | tests |

All versions are set in [Directory.Build.props](Directory.Build.props). The sample targets `net10.0`.

## Running it

No docker-compose services are needed. Use two terminals, both in this folder.

```bash
# terminal 1: the server, on plain HTTP/2 at http://localhost:5004
dotnet run --project RacerServer

# terminal 2: the client, which races until Ctrl+C
dotnet run --project RacerClient
```

The client prints a fresh block of standings after every update it sends (the speeds are random):

```
RacerClient connecting to http://localhost:5004
Starting race. Press Ctrl+C to stop.

--- Standings ---
  #1  Racer-A      150.4 km/h

--- Standings ---
  #1  Racer-B      156.8 km/h
  #2  Racer-A      150.4 km/h

--- Standings ---
  #1  Racer-C      188.1 km/h
  #2  Racer-B      156.8 km/h
  #3  Racer-A      150.4 km/h
...
```

## Testing it

```bash
dotnet test --solution RacerWithGrpc.slnx
```

One test runs the server in process on ASP.NET Core's TestServer and races three updates through a real
`GrpcChannel`, both streams at once, checking every snapshot that comes back. Another calls the handler as a
plain function, with no host.

## Walkthrough

1. [RacerContracts/Contracts.cs](RacerContracts/Contracts.cs): `IRacingService.RaceAsync` takes an
   `IAsyncEnumerable<RacerUpdate>` and returns an `IAsyncEnumerable<RacePosition>`, which is how protobuf-net.Grpc
   spells a bidirectional stream.
2. [RacerServer/RacingGrpcService.cs](RacerServer/RacingGrpcService.cs): the hand-written bridge, two nested
   `await foreach` loops.
3. [RacerServer/RaceStreamHandler.cs](RacerServer/RaceStreamHandler.cs): a streaming handler that records one
   racer's speed in the singleton `RaceState` and returns the standings.
4. [RacerServer/Program.cs](RacerServer/Program.cs): the server's bootstrapping (docs region
   `sample_racer_server_bootstrapping`).
5. [RacerClient/Program.cs](RacerClient/Program.cs): the client, producing updates as an `IAsyncEnumerable` and
   reading the standings off the same call (docs region `sample_racer_client_bidirectional_streaming`).

## Where it came from

Moved from [`src/Samples/RacerWithGrpc`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/RacerWithGrpc)
in JasperFx/wolverine, with both docs regions kept. What changed on the way: WolverineFx 7 packages from
nuget.org in place of project references, the handler became a static method taking `RaceState` as a parameter,
the HTTP/2 endpoint moved into `appsettings.json`, Ctrl+C now ends the client cleanly, and tests added.
