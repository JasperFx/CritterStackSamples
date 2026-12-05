# GreeterWithGrpcErrors

Rich gRPC error details with Wolverine: the gRPC counterpart to `ProblemDetails` and
`ValidationProblemDetails` in Wolverine.Http. Two RPCs fail in the two supported ways, and each failure reaches
the client as an `RpcException` with a `google.rpc.Status` in the `grpc-status-details-bin` trailer:

| RPC | What goes wrong | Status code | Detail payload |
|-----|-----------------|-------------|----------------|
| `Greet` | a FluentValidation rule fails | `InvalidArgument` | `google.rpc.BadRequest`, one `FieldViolation` per failure |
| `Farewell` | the handler throws `GreetingForbiddenException` | `FailedPrecondition` | `google.rpc.PreconditionFailure` |

It goes with the [gRPC samples](https://wolverine.netlify.app/guide/grpc/samples#greeterwithgrpcerrors) and
[Error Handling](https://wolverine.netlify.app/guide/grpc/errors) pages of the Wolverine docs.

## Packages and versions

| Package | Version | Used by |
|---------|---------|---------|
| WolverineFx.FluentValidation.Grpc | 7.0.0-rc.5 | Server (brings WolverineFx.Grpc and WolverineFx.FluentValidation) |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.5 | Server |
| protobuf-net.Grpc | 1.2.2 | Messages, Client |
| Grpc.Net.Client, Grpc.StatusProto | 2.76.0 | Client |
| Google.Api.CommonProtos | 2.16.0 | Client |
| Alba | 9.0.0 | tests |
| xunit.v3 | 4.0.4 | tests |

All versions are set in [Directory.Build.props](Directory.Build.props) and the project files. The sample
targets `net10.0`.

## Running it

No docker-compose services are needed. Use two terminals, both in this folder.

```bash
# terminal 1: the server, on plain HTTP/2 at http://localhost:5005
dotnet run --project Server

# terminal 2: the client
dotnet run --project Client
```

The client prints:

```
=== Valid call ===
  -> Hello, Erik

=== Validation failure (BadRequest) ===
  gRPC status : InvalidArgument
  rich code   : InvalidArgument
  BadRequest:
    - Name: Name is required
    - Age: Age must be positive

=== Domain exception (PreconditionFailure) ===
  gRPC status : FailedPrecondition
  rich code   : FailedPrecondition
  PreconditionFailure:
    - [policy.banned_name] voldemort: name is on the banned list
```

## Testing it

```bash
dotnet test --solution GreeterWithGrpcErrors.slnx
```

The tests run the server in process on ASP.NET Core's TestServer and call it through a real `GrpcChannel`.
They read the rich status back with `GetRpcStatus()` and `GetDetail<T>()` and check every field violation and
the precondition violation, as well as the calls that succeed.

## Walkthrough

1. [Server/Greeting.cs](Server/Greeting.cs): the `Greet` handler and its `GreetRequestValidator`, side by side.
   The handler only ever sees a valid request.
2. [Server/Farewell.cs](Server/Farewell.cs): the `Farewell` handler, which throws an ordinary domain exception,
   never an `RpcException`.
3. [Server/Program.cs](Server/Program.cs): `UseFluentValidation()`, `UseGrpcRichErrorDetails(...)` with a
   `MapException<GreetingForbiddenException>` that builds the `PreconditionFailure`, and
   `UseFluentValidationGrpcErrorDetails()` for `ValidationException` to `BadRequest`.
4. [Server/GreeterGrpcService.cs](Server/GreeterGrpcService.cs): a hand-written code-first service, one-line
   forwards to the bus, so the validation middleware runs exactly as it would for any other message.
5. [Client/Program.cs](Client/Program.cs): `ex.GetRpcStatus()`, then `detail.Is(...)` and `Unpack<T>()` for each
   packed detail.

## Where it came from

Moved from [`src/Samples/GreeterWithGrpcErrors`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/GreeterWithGrpcErrors)
in JasperFx/wolverine. What changed on the way: WolverineFx 7 packages from nuget.org in place of project
references; `GreetRequestValidator` moved from the shared Messages project into the server beside its handler,
so Wolverine.FluentValidation finds it by scanning and the explicit `AddScoped<IValidator<GreetRequest>, ...>`
registration (and the client's FluentValidation reference) is gone; the HTTP/2 endpoint moved into
`appsettings.json`; and tests added.
