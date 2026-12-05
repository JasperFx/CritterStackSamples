using GreeterProtoFirstGrpc.Messages;
using Wolverine.Grpc;

namespace GreeterProtoFirstGrpc.Server;

/// <summary>
///     The whole gRPC service. Grpc.Tools generates <c>Greeter.GreeterBase</c> from greeter.proto; this abstract
///     stub marks it for Wolverine, which generates a concrete subclass at startup that overrides every RPC
///     (unary, server streaming and client streaming alike) and forwards it to the matching
///     <c>IMessageBus</c> call. The logic is in <see cref="GreeterHandler" />.
/// </summary>
[WolverineGrpcService]
public abstract class GreeterGrpcService : Greeter.GreeterBase;
