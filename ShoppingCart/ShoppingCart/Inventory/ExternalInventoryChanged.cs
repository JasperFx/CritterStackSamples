using Wolverine.Persistence.EventSourcing;

namespace ShoppingCart.Inventory;

// The Inventory chapter: the inventory system reports how many of a product are in stock (Understanding
// Eventsourcing, ch. 16, 24 and 25).

/// <summary>The inventory system's message on the Kafka topic <c>inventories</c>: the current inventory of one product</summary>
public record ExternalInventoryChanged(Guid ProductId, int Inventory);

/// <summary>The inventory system reported a product's inventory</summary>
public record InventoryChanged(Guid ProductId, int Inventory);

/// <summary>
/// The Inventory Translator: records the inventory system's report as an internal event, on the product's stream.
/// There is "very few logic involved, so there is no need for validation" (p.358-364).
/// </summary>
public static class ExternalInventoryChangedHandler
{
    // The product is loaded only to name the stream the event goes to: nothing is decided against it
    public static InventoryChanged Handle(ExternalInventoryChanged message, [WriteModel] Product? product)
        => new(message.ProductId, message.Inventory);
}
