using ShoppingCart.Inventory;
using ShoppingCart.PriceChange;

namespace ShoppingCart;

/// <summary>
/// One stream per product, keyed by the product's id, for what the inventory system and the pricing system report.
/// </summary>
/// <remarks>
/// The book keeps two streams per product, Inventory and Pricing, both keyed by the product's id (Understanding
/// Eventsourcing, p.358 and p.389). Marten's stream ids are unique across stream types, so two streams cannot share the
/// product's id, and both translations record into this one. Nothing decides against it: the translations record what
/// they are told (p.358-364).
/// </remarks>
public class Product
{
    public Guid Id { get; set; }

    /// <summary>The inventory the inventory system last reported</summary>
    public int Inventory { get; set; }

    /// <summary>The price the pricing system last reported</summary>
    public decimal Price { get; set; }

    public void Apply(InventoryChanged e) => Inventory = e.Inventory;

    public void Apply(PriceChanged e) => Price = e.NewPrice;
}
