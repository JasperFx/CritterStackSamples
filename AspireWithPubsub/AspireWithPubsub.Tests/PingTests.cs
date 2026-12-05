using Alba;
using JasperFx.Core;
using Wolverine;
using Wolverine.Tracking;

namespace AspireWithPubsub.Tests;

[Collection(nameof(AppCollection))]
public class PingTests(AppFixture fixture)
{
    private IAlbaHost Host => fixture.Host;

    [Fact]
    public async Task a_ping_posted_over_http_goes_through_pubsub_and_back()
    {
        PingSent? sent = null;

        async Task postAPing(IMessageContext _)
        {
            var result = await Host.Scenario(x => x.Post.Url("/pings"));
            sent = await result.ReadAsJsonAsync<PingSent>();
        }

        // Waits until the Ping that POST /pings cascades has been published to the topic,
        // received from the subscription and handled
        var session = await Host.TrackActivity()
            // Wait for the trip through the broker too, not only for the send
            .IncludeExternalTransports()
            .Timeout(1.Minutes())
            .ExecuteAndWaitAsync(postAPing);

        session.Sent.MessagesOf<Ping>().ShouldContain(x => x.Id == sent!.Id);
        session.Executed.MessagesOf<Ping>().ShouldContain(x => x.Id == sent!.Id);

        var count = await Host.GetAsJson<PingCount>("/pings");
        count!.Handled.ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task the_health_endpoints_answer()
    {
        // Every check, including Wolverine's runtime, listeners and the Pub/Sub connection
        await Host.Scenario(x => x.Get.Url("/health"));

        // Only the "self" liveness check
        await Host.Scenario(x => x.Get.Url("/alive"));
    }
}
