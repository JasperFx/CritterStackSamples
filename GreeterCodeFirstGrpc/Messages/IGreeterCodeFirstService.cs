using System.ServiceModel;
using ProtoBuf;
using ProtoBuf.Grpc;

namespace GreeterCodeFirstGrpc.Messages;

/// <summary>
///     The code-first gRPC contract, shared by the server and its clients. It carries only
///     <c>[ServiceContract]</c>, so this project needs nothing from Wolverine. The server registers it with
///     <c>IncludeCodeFirstContract&lt;IGreeterCodeFirstService&gt;()</c>, and Wolverine generates the
///     implementation at startup.
/// </summary>
[ServiceContract]
public interface IGreeterCodeFirstService
{
    // Unary
    Task<GreetReply> Greet(GreetRequest request, CallContext context = default);

    // Server streaming: an IAsyncEnumerable<T> return is protobuf-net.Grpc's "stream GreetReply"
    IAsyncEnumerable<GreetReply> StreamGreetings(StreamGreetingsRequest request, CallContext context = default);

    // Client streaming: an IAsyncEnumerable<T> parameter is the inbound stream, folded into one reply
    Task<GreetingSummary> CollectGreetings(IAsyncEnumerable<GreetRequest> requests, CallContext context = default);
}

[ProtoContract]
public class GreetRequest
{
    [ProtoMember(1)] public string Name { get; set; } = string.Empty;
}

[ProtoContract]
public class StreamGreetingsRequest
{
    [ProtoMember(1)] public string Name { get; set; } = string.Empty;
    [ProtoMember(2)] public int Count { get; set; }
}

[ProtoContract]
public class GreetReply
{
    [ProtoMember(1)] public string Message { get; set; } = string.Empty;
}

[ProtoContract]
public class GreetingSummary
{
    [ProtoMember(1)] public string Message { get; set; } = string.Empty;
    [ProtoMember(2)] public int Count { get; set; }
}
