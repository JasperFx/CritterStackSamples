using ShoppingCart.PriceChange;
using ShoppingCart.Submission;

namespace ShoppingCart.Items;

/// <summary>One cart session: the customer's cart from its first item on, keyed by the cart's id</summary>
/// <remarks>
/// Every command of the cart decides against it: Add Item, Remove Item, Clear Cart, Archive Item, Submit Cart and
/// Publish Cart (Understanding Eventsourcing, p.306 and p.408). It keeps only what those decisions need.
/// </remarks>
public class Cart
{
    public Guid Id { get; set; }

    /// <summary>The items in the cart, each with its product and price (the book's cart keeps both, ch. 26 and 27)</summary>
    public List<CartItem> Items { get; set; } = [];

    /// <summary>Whether the customer has ordered the cart</summary>
    public bool Submitted { get; set; }

    /// <summary>Whether the cart went to the order system</summary>
    public bool Published { get; set; }

    public static Cart Create(CartCreated e) => new() { Id = e.CartId };

    public void Apply(ItemAdded e) => Items.Add(new CartItem(e.ItemId, e.ProductId, e.Description, e.Image, e.Price));

    public void Apply(ItemRemoved e) => Items.RemoveAll(x => x.ItemId == e.ItemId);

    public void Apply(ItemArchived e) => Items.RemoveAll(x => x.ItemId == e.ItemId);

    public void Apply(CartCleared e) => Items.Clear();

    public void Apply(CartSubmitted e) => Submitted = true;

    public void Apply(CartPublished e) => Published = true;
}
