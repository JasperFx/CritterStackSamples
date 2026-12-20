// Written by hand: `scaffold --pending-specs` writes no specification for a translation slice.

namespace ShoppingCart.Specs.PriceChange;

// A translation: the pricing system's message comes in through the Kafka topic `price_changes`, and is recorded as an
// internal event (Understanding Eventsourcing, ch. 17 and 26)
[BobcatFeature("ExternalPriceChanged")]
[BobcatSlice(SliceType = typeof(ExternalPriceChanged))]
public class external_price_changed_feature(AppFixture app) : ShoppingCartSpec(app)
{
    // The pricing system reports a product going from 25.99 to 26.99: Price Changed (p.393)
    [BobcatSpec(Rule = "The pricing system's report is recorded as it is, without checks")]
    public async Task the_pricing_system_reports_a_price_change()
    {
        var theProduct = Guid.CreateVersion7();

        await WhenPublished(new ExternalPriceChanged(theProduct, 25.99m, 26.99m));

        ThenEvents(new PriceChanged(theProduct, 25.99m, 26.99m));
    }

    // The same report, as the pricing system really sends it: plain JSON on the Kafka topic `price_changes`. The
    // record carries no Wolverine envelope, so the handler receives a copy under an id of its own, and the act waits
    // for that copy to be handled rather than for the message it sent
    [BobcatSpec(Rule = "The pricing system's report is recorded as it is, without checks")]
    public async Task the_report_arrives_as_plain_json_on_the_price_changes_topic()
    {
        var theProduct = Guid.CreateVersion7();

        await WhenTracked("the pricing system writes a product going from 25.99 to 26.99 to the price_changes topic",
            bus => bus.BroadcastToTopicAsync("price_changes", new ExternalPriceChanged(theProduct, 25.99m, 26.99m)).AsTask(),
            tracking => tracking.WaitForExecutionOf<ExternalPriceChanged>());

        ThenEvents(new PriceChanged(theProduct, 25.99m, 26.99m));
    }
}
