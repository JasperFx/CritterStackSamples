using ProtoBuf.Grpc;
using RacerContracts;
using Wolverine;
using Wolverine.Grpc;

namespace RacerServer;

/// <summary>
///     The bidirectional-streaming endpoint, written by hand because Wolverine doesn't generate the bidi shape
///     for code-first contracts. It bridges the two streams one item at a time: for each
///     <see cref="RacerUpdate" /> the client sends, it calls <c>IMessageBus.StreamAsync&lt;T&gt;</c> and
///     re-yields every <see cref="RacePosition" /> the handler produces.
/// </summary>
[WolverineGrpcService]
public class RacingGrpcService(IMessageBus bus) : IRacingService
{
    public async IAsyncEnumerable<RacePosition> RaceAsync(
        IAsyncEnumerable<RacerUpdate> updates,
        CallContext context = default)
    {
        await foreach (var update in updates.WithCancellation(context.CancellationToken))
        {
            await foreach (var position in bus.StreamAsync<RacePosition>(update, context.CancellationToken))
            {
                yield return position;
            }
        }
    }
}
