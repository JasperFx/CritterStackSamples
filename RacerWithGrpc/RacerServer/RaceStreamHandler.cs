using RacerContracts;

namespace RacerServer;

/// <summary>
///     A Wolverine streaming handler, called through <c>IMessageBus.StreamAsync&lt;T&gt;</c> by
///     <see cref="RacingGrpcService" />. For each <see cref="RacerUpdate" /> it records the racer's speed and
///     yields the whole standings, one <see cref="RacePosition" /> per racer, fastest first.
/// </summary>
public static class RaceStreamHandler
{
    public static IAsyncEnumerable<RacePosition> Handle(RacerUpdate update, RaceState raceState)
    {
        raceState.UpdateSpeed(update.RacerId, update.Speed);

        return raceState.GetCurrentSpeeds()
            .OrderByDescending(x => x.Value)
            .Select((x, i) => new RacePosition { RacerId = x.Key, Position = i + 1, Speed = x.Value })
            .ToAsyncEnumerable();
    }
}

/// <summary>
///     Each racer's latest speed, shared across updates. A singleton in memory keeps the sample about
///     streaming; a real system would keep this in a read model.
/// </summary>
public class RaceState
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, double> _speeds = new();

    public void UpdateSpeed(string racerId, double speed) => _speeds[racerId] = speed;

    public IReadOnlyDictionary<string, double> GetCurrentSpeeds() => _speeds;
}
