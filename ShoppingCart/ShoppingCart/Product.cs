namespace ShoppingCart;

/// <summary>
/// One stream per product, keyed by the product's id, for what the inventory system and the pricing system report.
/// </summary>
/// <remarks>
/// The book keeps two streams per product, Inventory and Pricing, both keyed by the product's id (Understanding
/// Eventsourcing, p.358 and p.389). Marten's stream ids are unique across stream types, so two streams cannot share the
/// product's id, and both translations record into this one. Nothing decides against a product: the translations
/// append what they are told without loading it, and the Inventories view is what the cart reads. So the type only
/// names the stream's aggregate.
/// </remarks>
public class Product
{
    public Guid Id { get; set; }
}
