// Written by hand: `scaffold --pending-specs` writes no specification for a translation slice.

namespace ShoppingCart.Specs.Inventory;

// A translation: the inventory system's message comes in through the Kafka topic `inventories`, and is recorded as an
// internal event (Understanding Eventsourcing, ch. 16 and 24)
[BobcatFeature("ExternalInventoryChanged")]
[BobcatSlice(SliceType = typeof(ExternalInventoryChanged))]
public class external_inventory_changed_feature(AppFixture app) : ShoppingCartSpec(app)
{
    // The inventory system reports a product at 17: Inventory Changed for the product at 17 (p.364)
    [BobcatSpec(Rule = "The inventory system's report is recorded as it is, without checks")]
    public async Task the_inventory_system_reports_a_products_inventory()
    {
        var theProduct = Guid.CreateVersion7();

        await WhenPublished(new ExternalInventoryChanged(theProduct, 17));

        ThenEvents(new InventoryChanged(theProduct, 17));
    }

    // The same report, as the inventory system really sends it: plain JSON on the Kafka topic `inventories`. The
    // record carries no Wolverine envelope, so the handler receives a copy under an id of its own, and the act waits
    // for that copy to be handled rather than for the message it sent
    [BobcatSpec(Rule = "The inventory system's report is recorded as it is, without checks")]
    public async Task the_report_arrives_as_plain_json_on_the_inventories_topic()
    {
        var theProduct = Guid.CreateVersion7();

        await WhenTracked("the inventory system writes a product at 17 to the inventories topic",
            bus => bus.BroadcastToTopicAsync("inventories", new ExternalInventoryChanged(theProduct, 17)).AsTask(),
            tracking => tracking.WaitForExecutionOf<ExternalInventoryChanged>());

        ThenEvents(new InventoryChanged(theProduct, 17));
    }
}
