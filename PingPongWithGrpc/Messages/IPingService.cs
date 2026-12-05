using System.ServiceModel;
using ProtoBuf;
using ProtoBuf.Grpc;

namespace PingPongWithGrpc.Messages;

/// <summary>
///     The code-first gRPC contract shared by the Pinger (client) and the Ponger (server).
///     <c>[ServiceContract]</c> is what tells protobuf-net.Grpc to expose the interface as a gRPC service.
/// </summary>
[ServiceContract]
public interface IPingService
{
    Task<PongReply> Ping(PingRequest request, CallContext context = default);
}

[ProtoContract]
public class PingRequest
{
    [ProtoMember(1)] public string Message { get; set; } = string.Empty;
}

[ProtoContract]
public class PongReply
{
    [ProtoMember(1)] public string Echo { get; set; } = string.Empty;
    [ProtoMember(2)] public int HandledCount { get; set; }
}
