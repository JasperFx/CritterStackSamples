namespace ShoppingCart.Submission;

/// <summary>The submitted carts the publisher works through, keyed by the cart's id</summary>
/// <remarks>
/// On the book's board this view feeds the publishing processor (Understanding Eventsourcing, p.233). It is written
/// in the transaction that records Cart Submitted, so it is there when the processor is told about the cart.
/// </remarks>
public class SubmittedCartData
{
    public Guid Id { get; set; }
    public List<OrderedProduct> OrderedProducts { get; set; } = [];
    public decimal TotalPrice { get; set; }

    public static SubmittedCartData Create(CartSubmitted e)
        => new() { Id = e.CartId, OrderedProducts = [.. e.OrderedProducts], TotalPrice = e.TotalPrice };
}
