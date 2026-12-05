using JasperFx.Core;
using Wolverine.Tracking;

namespace AspireWithRabbitMq.Tests;

[Collection(nameof(AppCollection))]
public class PingPongTests(AppFixture fixture)
{
    [Fact]
    public async Task a_ping_goes_to_the_ponger_and_its_pong_comes_back()
    {
        var number = Random.Shared.Next(1_000_000, int.MaxValue);

        // Tracks both services, and waits for the trips through RabbitMQ in both directions
        var session = await fixture.Pinger.TrackActivity()
            .AlsoTrack(fixture.Ponger)
            .IncludeExternalTransports()
            .Timeout(1.Minutes())
            .SendMessageAndWaitAsync(new PingMessage(number));

        session.Executed.MessagesOf<PingMessage>().ShouldContain(x => x.Number == number);
        session.Executed.MessagesOf<PongMessage>().ShouldContain(x => x.Number == number);
    }

    [Fact]
    public async Task both_services_answer_the_health_endpoints()
    {
        foreach (var service in new[] { fixture.Pinger, fixture.Ponger })
        {
            await service.Scenario(x => x.Get.Url("/health"));
            await service.Scenario(x => x.Get.Url("/alive"));
        }
    }
}
