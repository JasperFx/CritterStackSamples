using Marten;
using Marten.AspNetCore;
using ShoppingCart.PriceChange;
using Wolverine.Http;

namespace ShoppingCart.Items;

/// <summary>What the cart screen shows: the items in the cart and their total</summary>
/// <remarks>
/// The book's "live report": folded from the cart's events each time it is read, never stored (Understanding
/// Eventsourcing, p.328 and p.336-337). Registered with <c>LiveStreamAggregation</c> in Program.cs.
/// </remarks>
public class CartItems
{
    public Guid Id { get; set; }
    public List<CartItem> Items { get; set; } = [];

    /// <summary>The sum of the items' prices. It exists only on the screen (p.192)</summary>
    public decimal TotalPrice { get; set; }

    public static CartItems Create(CartCreated e) => new() { Id = e.CartId };

    public void Apply(ItemAdded e)
    {
        Items.Add(new CartItem(e.ItemId, e.ProductId, e.Description, e.Image, e.Price));
        TotalPrice = Items.Sum(x => x.Price);
    }

    public void Apply(ItemRemoved e) => remove(e.ItemId);

    // An archived item leaves the cart like a removed one (p.266)
    public void Apply(ItemArchived e) => remove(e.ItemId);

    public void Apply(CartCleared e)
    {
        Items.Clear();
        TotalPrice = 0;
    }

    private void remove(Guid itemId)
    {
        Items.RemoveAll(x => x.ItemId == itemId);
        TotalPrice = Items.Sum(x => x.Price);
    }
}

/// <summary>One line of the cart</summary>
public record CartItem(Guid ItemId, Guid ProductId, string Description, string Image, decimal Price);

/// <summary>The customer opens the cart</summary>
public static class CartItemsEndpoint
{
    // Folded from the cart's events and written straight to the response; 404 for a cart nobody started. Marten's
    // StreamAggregate takes the document session, but a GET saves nothing
    [WolverineGet("/api/carts/{cartId}")]
    public static StreamAggregate<CartItems> Get(Guid cartId, IDocumentSession session) => new(session, cartId);
}
