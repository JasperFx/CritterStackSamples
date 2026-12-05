using System.ServiceModel;
using ProtoBuf;
using ProtoBuf.Grpc;

namespace GreeterWithGrpcErrors.Messages;

/// <summary>
///     The code-first contract shared by the server and the client. <c>Greet</c> fails validation when the
///     request is bad, and comes back with a <c>google.rpc.BadRequest</c>; <c>Farewell</c> refuses some names
///     with a domain exception, and comes back with a <c>google.rpc.PreconditionFailure</c>.
/// </summary>
[ServiceContract]
public interface IGreeterService
{
    Task<GreetReply> Greet(GreetRequest request, CallContext context = default);

    Task<FarewellReply> Farewell(FarewellRequest request, CallContext context = default);
}

[ProtoContract]
public class GreetRequest
{
    [ProtoMember(1)] public string Name { get; set; } = string.Empty;
    [ProtoMember(2)] public int Age { get; set; }
}

[ProtoContract]
public class GreetReply
{
    [ProtoMember(1)] public string Message { get; set; } = string.Empty;
}

[ProtoContract]
public class FarewellRequest
{
    [ProtoMember(1)] public string Name { get; set; } = string.Empty;
}

[ProtoContract]
public class FarewellReply
{
    [ProtoMember(1)] public string Message { get; set; } = string.Empty;
}
