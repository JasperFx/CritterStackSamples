namespace ShoppingCart.Submission;

// The Submission chapter: the customer orders the cart, and the cart is published to the order system.

public record SubmitCart(Guid CartId);
public record CartSubmitted(Guid CartId, IReadOnlyList<OrderedProduct> OrderedProducts, decimal TotalPrice);

/// <summary>A product in a submitted cart, at the price it had when the cart was submitted</summary>
public record OrderedProduct(Guid ProductId, decimal Price);

public record PublishCart(Guid CartId, IReadOnlyList<OrderedProduct> OrderedProducts, decimal TotalPrice);
public record CartPublished(Guid CartId);
public record CartPublicationFailed(Guid CartId);

/// <summary>What the order system receives: the whole submitted cart</summary>
public record ExternalCartPublished(Guid CartId, IReadOnlyList<OrderedProduct> OrderedProducts, decimal TotalPrice);

/// <summary>The submitted carts the publisher works through</summary>
public class SubmittedCartData
{
    public Guid Id { get; set; }
    public List<OrderedProduct> OrderedProducts { get; set; } = [];
    public decimal TotalPrice { get; set; }
}
