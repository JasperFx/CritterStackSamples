using Wolverine.Http;
using Wolverine.Persistence;

namespace ShoppingCart.Inventory;

/// <summary>How many of a product are in stock, next to each item on the cart screen, keyed by the product's id</summary>
/// <remarks>
/// A database projection, not a live one: there is a stream per product, and they can grow long (Understanding
/// Eventsourcing, p.367-368). Projected asynchronously, so it lags a little, which the experts accept because every
/// order is reviewed later anyway (p.376-377).
/// </remarks>
public class Inventories
{
    public Guid Id { get; set; }
    public int Inventory { get; set; }

    // The inventory system reports the current inventory, not a change, so the latest report wins (p.358, p.372)
    public void Apply(InventoryChanged e) => Inventory = e.Inventory;
}

/// <summary>The cart screen asks how many of a product are in stock (p.380)</summary>
public static class GetInventoriesEndpoint
{
    [WolverineGet("/api/inventories/{productId}")]
    public static Inventories Get([Entity("productId", Required = true)] Inventories inventories) => inventories;
}
