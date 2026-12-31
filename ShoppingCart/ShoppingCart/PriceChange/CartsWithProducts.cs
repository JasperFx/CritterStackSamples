using ShoppingCart.Items;

namespace ShoppingCart.PriceChange;

/// <summary>Which products each cart holds, so a price change finds the carts it affects</summary>
/// <remarks>
/// Built for that use only, not as a general list of active carts (Understanding Eventsourcing, p.261-262). Projected
/// asynchronously, as the book's tracking processor is, so a price change that comes right after an item was added
/// can miss that cart: an open question on the model (p.404, p.411).
/// </remarks>
public class CartsWithProducts
{
    public Guid Id { get; set; }
    public List<CartProduct> Products { get; set; } = [];

    public void Apply(ItemAdded e) => Products.Add(new CartProduct(e.ItemId, e.ProductId));

    public void Apply(ItemRemoved e) => Products.RemoveAll(x => x.ItemId == e.ItemId);

    public void Apply(ItemArchived e) => Products.RemoveAll(x => x.ItemId == e.ItemId);

    public void Apply(CartCleared e) => Products.Clear();
}

/// <summary>A cart's item and the product it is</summary>
public record CartProduct(Guid ItemId, Guid ProductId);
