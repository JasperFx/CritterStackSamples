using Wolverine.Persistence;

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
    // Nothing is decided against the product, so nothing is loaded: the first report about a product starts its stream
    public static AppendEvents<Product> Handle(ExternalPriceChanged message)
        => Storage.AppendEvents<Product>(message.ProductId,
            new PriceChanged(message.ProductId, message.OldPrice, message.NewPrice));
}
