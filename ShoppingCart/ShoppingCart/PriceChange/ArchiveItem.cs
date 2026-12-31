using Marten;
using ShoppingCart.Items;
using Wolverine;
using Wolverine.Persistence.EventSourcing;

namespace ShoppingCart.PriceChange;

/// <summary>Takes a product out of one cart</summary>
public record ArchiveItem(Guid CartId, Guid ProductId);

/// <summary>An item left the cart because its product's price changed</summary>
public record ItemArchived(Guid CartId, Guid ItemId);

/// <summary>
/// The archive processor: told about Price Changed as it is recorded, it finds every cart that holds the product and
/// issues one Archive Item per cart (Understanding Eventsourcing, p.263-264 and p.405-406)
/// </summary>
public static class PriceChangedHandler
{
    public static async Task<IReadOnlyList<CartsWithProducts>> LoadAsync(PriceChanged changed, IQuerySession session, CancellationToken token)
        => await session.Query<CartsWithProducts>()
            .Where(x => x.Products.Any(p => p.ProductId == changed.ProductId))
            .ToListAsync(token);

    public static OutgoingMessages Handle(PriceChanged changed, IReadOnlyList<CartsWithProducts> carts)
    {
        var messages = new OutgoingMessages();
        foreach (var cart in carts) messages.Add(new ArchiveItem(cart.Id, changed.ProductId));
        return messages;
    }
}

/// <summary>
/// The cart decides which of its items are the product, and archives them. An item that already left the cart, because
/// Carts with Products lagged behind, is left alone, with no event and no error (p.408-410).
/// </summary>
public static class ArchiveItemHandler
{
    public static EventsToAppend Handle(ArchiveItem command, [WriteModel] Cart cart)
    {
        var events = new EventsToAppend();
        foreach (var item in cart.Items.Where(x => x.ProductId == command.ProductId))
            events.Add(new ItemArchived(command.CartId, item.ItemId));

        return events;
    }
}
