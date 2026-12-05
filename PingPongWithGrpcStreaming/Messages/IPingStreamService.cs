using System.ServiceModel;
using ProtoBuf;
using ProtoBuf.Grpc;

namespace PingPongWithGrpcStreaming.Messages;

/// <summary>
///     A code-first contract with a server-streaming RPC. Returning <see cref="IAsyncEnumerable{T}" /> is how
///     protobuf-net.Grpc spells <c>returns (stream PongReply)</c> in a .proto file.
/// </summary>
[ServiceContract]
public interface IPingStreamService
{
    IAsyncEnumerable<PongReply> PingStream(PingStreamRequest request, CallContext context = default);
}

[ProtoContract]
public class PingStreamRequest
{
    [ProtoMember(1)] public string Message { get; set; } = string.Empty;
    [ProtoMember(2)] public int Count { get; set; }
}

[ProtoContract]
public class PongReply
{
    [ProtoMember(1)] public string Echo { get; set; } = string.Empty;
    [ProtoMember(2)] public int HandledCount { get; set; }
}
