namespace ShoppingCart.Items;

// The Items chapter: a customer adds items to a cart session, removes them, or clears the cart.
// Names follow the book's board. "aggregateId" became CartId, the name the book offers for it.

public record AddItem(Guid CartId, string Description, string Image, decimal Price, Guid ItemId, Guid ProductId);
public record RemoveItem(Guid CartId, Guid ItemId);
public record ClearCart(Guid CartId);

public record CartCreated(Guid CartId);
public record ItemAdded(Guid CartId, string Description, string Image, decimal Price, Guid ItemId, Guid ProductId);
public record ItemRemoved(Guid CartId, Guid ItemId);
public record CartCleared(Guid CartId);

/// <summary>One cart session: the customer's cart from its first item on</summary>
public class Cart
{
    public Guid Id { get; set; }

    /// <summary>The items in the cart, each with its product and price (the book's cart keeps both, ch. 26 and 27)</summary>
    public List<CartItem> Items { get; set; } = [];
}

/// <summary>What the cart screen shows: the items in the cart and their total</summary>
public class CartItems
{
    public Guid Id { get; set; }
    public List<CartItem> Items { get; set; } = [];
    public decimal TotalPrice { get; set; }
}

public record CartItem(Guid ItemId, Guid ProductId, string Description, string Image, decimal Price);
