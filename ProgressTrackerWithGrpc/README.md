# ProgressTrackerWithGrpc

A realistic server stream: the client submits a job, and the server streams back a `JobProgress` per completed
step. The client runs one job to the end and cancels a second one part way; the caller's cancellation reaches
the handler, so the server stops working on it too. The implementation is generated: there's no service class,
only a handler.

It goes with the [gRPC samples](https://wolverine.netlify.app/guide/grpc/samples#progresstrackerwithgrpc) and
[Streaming](https://wolverine.netlify.app/guide/grpc/streaming) pages of the Wolverine docs.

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
# terminal 1: the server, on plain HTTP/2 at http://localhost:5009
dotnet run --project Server

# terminal 2: the client
dotnet run --project Client
```

The client prints:

```
=== Full job (10 steps) ===
  [ 10%] [build] Completed step 1/10
  [ 20%] [build] Completed step 2/10
  ...
  [100%] [build] Completed step 10/10
Job complete.

=== Cancelled job (client cancels at step 3) ===
  [ 10%] [deploy] Completed step 1/10
  [ 20%] [deploy] Completed step 2/10
  [ 30%] [deploy] Completed step 3/10
  Job cancelled by client.
```

## Testing it

```bash
dotnet test --solution ProgressTrackerWithGrpc.slnx
```

The tests run the server in process on ASP.NET Core's TestServer and read the stream through a real
`GrpcChannel`: a full job with every step and percentage, and a client that cancels after step 3 and gets
`StatusCode.Cancelled`.

## Walkthrough

1. [Messages/IProgressTrackerService.cs](Messages/IProgressTrackerService.cs): one server-streaming RPC,
   `IAsyncEnumerable<JobProgress> RunJob(RunJobRequest, CallContext)`.
2. [Server/JobHandler.cs](Server/JobHandler.cs): the handler, yielding progress as it goes and threading the
   cancellation token into the work itself.
3. [Server/Program.cs](Server/Program.cs): `AddWolverineGrpc(grpc => grpc.IncludeCodeFirstContract<IProgressTrackerService>())`
   is all it takes to get the generated implementation.
4. [Client/Program.cs](Client/Program.cs): the full job, then the cancelled one, caught as an `RpcException`
   with `StatusCode.Cancelled`.

## Where it came from

Moved from [`src/Samples/ProgressTrackerWithGrpc`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/ProgressTrackerWithGrpc)
in JasperFx/wolverine. What changed on the way: the contract used to carry `[WolverineGrpcService]`, which made
the shared Messages project (and so the client) reference WolverineFx.Grpc, and the server needed
`opts.Discovery.IncludeAssembly(...)` to find it. It's now registered with `IncludeCodeFirstContract<T>()`, as in
[GreeterCodeFirstGrpc](../GreeterCodeFirstGrpc/), so the contracts need only protobuf-net.Grpc. Also: WolverineFx
7 packages from nuget.org, the HTTP/2 endpoint moved into `appsettings.json`, and tests added.
