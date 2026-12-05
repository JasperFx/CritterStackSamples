using System.ServiceModel;
using ProtoBuf;
using ProtoBuf.Grpc;

namespace RacerContracts;

/// <summary>
///     A speed update sent from a racer (the client) to the race server.
/// </summary>
[ProtoContract]
public class RacerUpdate
{
    [ProtoMember(1)] public string RacerId { get; set; } = string.Empty;

    /// <summary>Current speed in km/h</summary>
    [ProtoMember(2)] public double Speed { get; set; }
}

/// <summary>
///     One racer's place in the standings, streamed back from the server to the client.
/// </summary>
[ProtoContract]
public class RacePosition
{
    [ProtoMember(1)] public string RacerId { get; set; } = string.Empty;

    /// <summary>1 is leading</summary>
    [ProtoMember(2)] public int Position { get; set; }

    /// <summary>Current speed in km/h</summary>
    [ProtoMember(3)] public double Speed { get; set; }
}

/// <summary>
///     A code-first contract with a <b>bidirectional streaming</b> RPC. In protobuf-net.Grpc an
///     <c>IAsyncEnumerable&lt;T&gt;</c> parameter is the client-to-server stream and an
///     <c>IAsyncEnumerable&lt;T&gt;</c> return is the server-to-client stream.
/// </summary>
[ServiceContract]
public interface IRacingService
{
    [OperationContract]
    IAsyncEnumerable<RacePosition> RaceAsync(IAsyncEnumerable<RacerUpdate> updates, CallContext context = default);
}
