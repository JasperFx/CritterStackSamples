using Alba;
using JasperFx.Core;
using Wolverine;
using Wolverine.Tracking;

namespace AspireWithLocalStack.Tests;

[Collection(nameof(AppCollection))]
public class PingTests(AppFixture fixture)
{
    private IAlbaHost Host => fixture.Host;

    [Fact]
    public async Task a_ping_goes_out_through_sqs_and_its_pong_comes_back_through_sns()
    {
        PingSent? sent = null;

        async Task postAPing(IMessageContext _)
        {
            var result = await Host.Scenario(x => x.Post.Url("/pings"));
            sent = await result.ReadAsJsonAsync<PingSent>();
        }

        // Waits until the Ping has gone through its SQS queue, and the Pong it cascaded has gone
        // through the SNS topic and the SQS queue subscribed to it
        var session = await Host.TrackActivity()
            .IncludeExternalTransports()
            .Timeout(1.Minutes())
            .ExecuteAndWaitAsync(postAPing);

        session.Executed.MessagesOf<Ping>().ShouldContain(x => x.Id == sent!.Id);
        session.Executed.MessagesOf<Pong>().ShouldContain(x => x.Id == sent!.Id);

        var count = await Host.GetAsJson<PongCount>("/pings");
        count!.Received.ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task the_health_endpoints_answer()
    {
        // Every check, including Wolverine's runtime, listeners and broker connections
        await Host.Scenario(x => x.Get.Url("/health"));

        // Only the "self" liveness check
        await Host.Scenario(x => x.Get.Url("/alive"));
    }
}
