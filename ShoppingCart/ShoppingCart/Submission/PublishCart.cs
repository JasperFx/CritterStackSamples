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
/// Publishing the cart failed. The business records it instead of parking it in a dead letter queue, so it can help
/// the customer at once (p.438-441)
/// </summary>
public record CartPublicationFailed(Guid CartId);

/// <summary>
/// What the order system receives on the Kafka topic <c>published_carts</c>: the whole submitted cart, not the cart's
/// low-level events (p.232, p.432-433)
/// </summary>
public record ExternalCartPublished(Guid CartId, IReadOnlyList<OrderedProduct> OrderedProducts, decimal TotalPrice);

/// <summary>
/// The cart publisher: told about Cart Submitted as it is recorded, it reads the cart's Submitted Cart Data and issues
/// Publish Cart; the cart then sends itself to the order system, or records that it could not (p.234-238, ch. 27)
/// </summary>
public static class PublishCartHandler
{
    public static PublishCart Handle(
        CartSubmitted submitted,
        [Entity(nameof(CartSubmitted.CartId), Required = true)] SubmittedCartData cart)
        => new(cart.Id, cart.OrderedProducts, cart.TotalPrice);

    // The durable outbox sends ExternalCartPublished only once Cart Published is recorded (see Program.cs)
    public static (EventsToAppend, OutgoingMessages) Handle(PublishCart command, [WriteModel] Cart cart)
    {
        if (!cart.Submitted)
            return (new EventsToAppend { new CartPublicationFailed(command.CartId) }, new OutgoingMessages());

        return (
            new EventsToAppend { new CartPublished(command.CartId) },
            new OutgoingMessages { new ExternalCartPublished(command.CartId, command.OrderedProducts, command.TotalPrice) });
    }
}
