using Wolverine.Persistence.EventSourcing;

namespace ShoppingCart.PriceChange;

// The Price Change chapter: when a product's price changes, the product leaves every cart that holds it, because a
// wrong price must never reach an order (Understanding Eventsourcing, ch. 17 and 26).

/// <summary>The pricing system's message on the Kafka topic <c>price_changes</c>: a product's old and new price</summary>
public record ExternalPriceChanged(Guid ProductId, decimal OldPrice, decimal NewPrice);

/// <summary>The pricing system reported a new price for a product</summary>
public record PriceChanged(Guid ProductId, decimal OldPrice, decimal NewPrice);

/// <summary>The Price Change Translator: records the pricing system's report as an internal event (p.388-392)</summary>
public static class ExternalPriceChangedHandler
{
    // The product is loaded only to name the stream the event goes to: nothing is decided against it
    public static PriceChanged Handle(ExternalPriceChanged message, [WriteModel] Product? product)
        => new(message.ProductId, message.OldPrice, message.NewPrice);
}
