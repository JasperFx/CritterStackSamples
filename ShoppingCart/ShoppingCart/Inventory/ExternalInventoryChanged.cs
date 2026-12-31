using Wolverine.Persistence;

namespace ShoppingCart.Inventory;

// The Inventory chapter: the inventory system reports how many of a product are in stock (Understanding
// Eventsourcing, ch. 16, 24 and 25).

/// <summary>The inventory system's message on the Kafka topic <c>inventories</c>: the current inventory of one product</summary>
public record ExternalInventoryChanged(Guid ProductId, int Inventory);

/// <summary>The inventory system reported a product's inventory</summary>
public record InventoryChanged(Guid ProductId, int Inventory);

/// <summary>
/// The Inventory Translator: records the inventory system's report as an internal event, on the product's stream. It
/// has almost no logic, so it checks nothing (p.358-364).
/// </summary>
public static class ExternalInventoryChangedHandler
{
    // Nothing is decided against the product, so nothing is loaded: the first report about a product starts its stream
    public static AppendEvents<Product> Handle(ExternalInventoryChanged message)
        => Storage.AppendEvents<Product>(message.ProductId, new InventoryChanged(message.ProductId, message.Inventory));
}
