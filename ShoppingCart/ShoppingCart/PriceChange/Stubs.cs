namespace ShoppingCart.PriceChange;

// The Price Change chapter: when a product's price changes, the product leaves every cart that holds it.

/// <summary>The pricing system's message: a product's old and new price</summary>
public record ExternalPriceChanged(Guid ProductId, decimal OldPrice, decimal NewPrice);

public record PriceChanged(Guid ProductId, decimal OldPrice, decimal NewPrice);

public record ArchiveItem(Guid CartId, Guid ProductId);
public record ItemArchived(Guid CartId, Guid ItemId);

/// <summary>A product's price, as the pricing system last reported it</summary>
public class Pricing
{
    public Guid Id { get; set; }
}

/// <summary>Which products each cart holds, so a price change finds the carts it affects</summary>
public class CartsWithProducts
{
    public Guid Id { get; set; }
    public List<CartProduct> Products { get; set; } = [];
}

public record CartProduct(Guid ItemId, Guid ProductId);
