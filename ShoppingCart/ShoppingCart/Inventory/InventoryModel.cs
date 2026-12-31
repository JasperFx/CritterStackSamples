using JasperFx.Events.EventModeling;

namespace ShoppingCart.Inventory;

/// <summary>
/// The Inventory chapter of the cart (Understanding Eventsourcing, ch. 16, 24 and 25)
/// </summary>
public class InventoryModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InDomain("Cart").InChapter("Inventory");

        model.Translation(nameof(ExternalInventoryChanged))
            .Command<ExternalInventoryChanged>()
            .TriggeredBy("The inventory system reports a product's inventory", TriggerKind.External)
            .ExternalSystem("Inventory system", ExternalSystemDirection.Inbound)
            .StartsOrAppendsTo<Product>()
            .Emits<InventoryChanged>()
            .Rule("The inventory system's report is recorded as it is, without checks");

        model.View<Inventories>()
            .From<InventoryChanged>()
            .Rule("A product's latest inventory report replaces the one before")
            .Question("Is a product out of stock at zero, or below a threshold? Ch. 15 announces a threshold, ch. 16 only uses zero");

        model.Query<Inventories>("GET /api/inventories/{productId}")
            .Actor("Customer").FromScreen("Cart")
            .TriggeredBy("The cart screen shows how many are in stock", TriggerKind.Human);
    }
}
