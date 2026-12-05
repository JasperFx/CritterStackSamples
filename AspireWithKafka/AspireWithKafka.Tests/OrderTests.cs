using JasperFx.Core;
using Wolverine.Tracking;

namespace AspireWithKafka.Tests;

[Collection(nameof(AppCollection))]
public class OrderTests(AppFixture fixture)
{
    [Fact]
    public async Task a_published_order_reaches_the_consumer_through_kafka()
    {
        var order = new OrderPlaced(Guid.NewGuid(), "PRODUCT-TEST", 3);

        // Tracks both services, and waits for the order to come off the "orders" topic in the consumer
        var session = await fixture.Publisher.TrackActivity()
            .AlsoTrack(fixture.Consumer)
            .IncludeExternalTransports()
            .Timeout(1.Minutes())
            .PublishMessageAndWaitAsync(order);

        session.Executed.MessagesOf<OrderPlaced>().ShouldContain(x => x.OrderId == order.OrderId);
    }

    [Fact]
    public async Task both_services_answer_the_health_endpoints()
    {
        foreach (var service in new[] { fixture.Publisher, fixture.Consumer })
        {
            await service.Scenario(x => x.Get.Url("/health"));
            await service.Scenario(x => x.Get.Url("/alive"));
        }
    }
}
