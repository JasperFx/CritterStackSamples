using PingPongWithGrpc.Messages;

namespace PingPongWithGrpc.Ponger;

/// <summary>
///     The Wolverine handler for <see cref="PingRequest" />. It knows nothing about gRPC: it's the same handler
///     you'd write for a message off a queue or an HTTP endpoint.
/// </summary>
public static class PingHandler
{
    public static PongReply Handle(PingRequest request, PingTracker tracker) => new()
    {
        Echo = request.Message,
        HandledCount = tracker.Increment()
    };
}

/// <summary>
///     A singleton counter, so the sample can show that every RPC really runs the handler.
/// </summary>
public class PingTracker
{
    private int _count;
    public int Count => _count;
    public int Increment() => Interlocked.Increment(ref _count);
}
