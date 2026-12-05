using System.Runtime.CompilerServices;
using PingPongWithGrpcStreaming.Messages;

namespace PingPongWithGrpcStreaming.Ponger;

/// <summary>
///     A Wolverine streaming handler: returning <c>IAsyncEnumerable&lt;T&gt;</c> is the whole contract. There's
///     no <c>IServerStreamWriter&lt;T&gt;</c> here; the gRPC layer writes each item to the wire as it's yielded,
///     and the same handler can be called in process with <c>IMessageBus.StreamAsync&lt;T&gt;()</c>.
/// </summary>
public static class PingStreamHandler
{
    public static async IAsyncEnumerable<PongReply> Handle(
        PingStreamRequest request,
        PingTracker tracker,
        // The caller's cancellation: a client that hangs up stops the loop
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        for (var i = 0; i < request.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return new PongReply
            {
                Echo = $"{request.Message}:{i}",
                HandledCount = tracker.Increment()
            };
            await Task.Yield();
        }
    }
}

/// <summary>
///     A singleton counter, so the sample can show that every item is produced as it's streamed, not batched.
/// </summary>
public class PingTracker
{
    private int _count;
    public int Count => _count;
    public int Increment() => Interlocked.Increment(ref _count);
}
