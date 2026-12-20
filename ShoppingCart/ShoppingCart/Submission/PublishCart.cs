using ShoppingCart.Items;
using Wolverine;
using Wolverine.Persistence;
using Wolverine.Persistence.EventSourcing;

namespace ShoppingCart.Submission;

/// <summary>Sends a submitted cart to the order system</summary>
public record PublishCart(Guid CartId, IReadOnlyList<OrderedProduct> OrderedProducts, decimal TotalPrice);

/// <summary>The cart went to the order system (Understanding Eventsourcing, p.434)</summary>
public record CartPublished(Guid CartId);

/// <summary>
/// Publish Cart came for a cart that was never submitted, so nothing went to the order system. The business records it
/// to follow up rather than parking a message in a dead letter queue (p.438-441).
/// </summary>
/// <remarks>
/// The cart publisher issues Publish Cart only after Cart Submitted, so this records a Publish Cart that reached a cart
/// some other way. The book also records a failure when the order system cannot take the cart; here the durable outbox
/// keeps retrying that send instead.
/// </remarks>
public record CartPublicationFailed(Guid CartId);

/// <summary>
/// What the order system receives on the Kafka topic <c>published_carts</c>: the whole submitted cart, not the cart's
/// low-level events (p.232, p.432-433)
/// </summary>
public record ExternalCartPublished(Guid CartId, IReadOnlyList<OrderedProduct> OrderedProducts, decimal TotalPrice);

/// <summary>
/// The cart publisher: told about Cart Submitted as it is recorded, it reads the cart's Submitted Cart Data and issues
/// Publish Cart (p.234-238, ch. 27)
/// </summary>
public static class CartSubmittedHandler
{
    public static PublishCart Handle(
        CartSubmitted submitted,
        [Entity(nameof(CartSubmitted.CartId))] SubmittedCartData cart)
        => new(cart.Id, cart.OrderedProducts, cart.TotalPrice);
}

/// <summary>
/// The cart sends itself to the order system, or records that it could not. A cart is published once: a Publish Cart
/// delivered again, after the cart went out, changes nothing and sends nothing.
/// </summary>
public static class PublishCartHandler
{
    // The durable outbox sends ExternalCartPublished only once Cart Published is recorded (see Program.cs)
    public static (EventsToAppend, OutgoingMessages) Handle(PublishCart command, [WriteModel] Cart cart)
    {
        if (cart.Published) return ([], []);

        if (!cart.Submitted) return ([new CartPublicationFailed(command.CartId)], []);

        return (
            [new CartPublished(command.CartId)],
            [new ExternalCartPublished(command.CartId, command.OrderedProducts, command.TotalPrice)]);
    }
}
