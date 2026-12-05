using ProtoBuf.Grpc.Client;
using RacerContracts;
using RacerServer;

namespace RacerWithGrpc.Tests;

[Collection(nameof(AppCollection))]
public class RaceTests(AppFixture fixture)
{
    [Fact]
    public async Task every_update_sent_up_streams_the_standings_back_down()
    {
        var racing = fixture.Channel.CreateGrpcService<IRacingService>();

        var positions = new List<RacePosition>();
        await foreach (var position in racing.RaceAsync(Updates(("A", 150), ("B", 190), ("C", 170))))
        {
            positions.Add(position);
        }

        // One snapshot per update, each with every racer seen so far: 1, then 2, then 3 positions
        positions.Count.ShouldBe(6);

        var final = positions.TakeLast(3).ToArray();
        final.Select(x => x.RacerId).ShouldBe(["B", "C", "A"]);
        final.Select(x => x.Position).ShouldBe([1, 2, 3]);
        final.Select(x => x.Speed).ShouldBe([190, 170, 150]);
    }

    [Fact]
    public async Task the_handler_ranks_racers_by_speed()
    {
        // The handler on its own, no gRPC and no host
        var state = new RaceState();
        await RaceStreamHandler.Handle(new RacerUpdate { RacerId = "slow", Speed = 100 }, state).ToListAsync(TestContext.Current.CancellationToken);

        var standings = await RaceStreamHandler.Handle(new RacerUpdate { RacerId = "fast", Speed = 200 }, state)
            .ToListAsync(TestContext.Current.CancellationToken);

        standings.Select(x => (x.RacerId, x.Position)).ShouldBe([("fast", 1), ("slow", 2)]);
    }

    private static async IAsyncEnumerable<RacerUpdate> Updates(params (string racer, double speed)[] updates)
    {
        foreach (var (racer, speed) in updates)
        {
            yield return new RacerUpdate { RacerId = racer, Speed = speed };
            await Task.Yield();
        }
    }
}
