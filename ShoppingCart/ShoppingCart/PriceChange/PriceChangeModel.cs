using JasperFx.Events.EventModeling;
using ShoppingCart.Items;

namespace ShoppingCart.PriceChange;

/// <summary>
/// The Price Change chapter of the cart (Understanding Eventsourcing, ch. 17 and 26)
/// </summary>
public class PriceChangeModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InDomain("Cart").InChapter("Price Change");

        model.Translation(nameof(ExternalPriceChanged))
            .Command<ExternalPriceChanged>()
            .TriggeredBy("The pricing system reports a price change", TriggerKind.External)
            .ExternalSystem("Pricing system", ExternalSystemDirection.Inbound)
            .StartsOrAppendsTo<Product>()
            .Emits<PriceChanged>()
            .Rule("The pricing system's report is recorded as it is, without checks");

        model.View<CartsWithProducts>()
            .From<ItemAdded>()
            .From<ItemRemoved>()
            .From<CartCleared>()
            .From<ItemArchived>()
            .Rule("A cart is listed for a product while it holds an item of that product")
            .Question("Is a cart that was already submitted still listed?");

        // The list of products is gathered from the items added
        model.Shape<CartsWithProducts>()
            .Field("Products").Many().From<ItemAdded>(x => x.ProductId);

        // The cart knows which of its items holds the product (ch. 26)
        model.Shape<ItemArchived>()
            .Field("ItemId").From<Cart>(x => x.Items);

        model.Automation(nameof(ArchiveItem))
            .Actor("Bot")
            .TriggeredBy("A product's price changed", TriggerKind.MessageHandler)
            .On<PriceChanged>()
            .Reads<CartsWithProducts>()
            .Command<ArchiveItem>()
            .Against<Cart>()
            .Emits<ItemArchived>()
            .Rule("When a product's price changes, it leaves every cart that holds it")
            .Rule("An item that already left the cart is left alone")
            .Question("Does a price decrease, or a price that did not change, also remove the product?")
            .Question("If archiving fails for some carts, is everything rolled back, or are only the failed carts retried?")
            .Question("Is it acceptable that a price change right after an item was added misses that cart?")
            .Question("How is the customer told, and does the customer get a voucher at the old price? (Marketing's wish, on the backlog)");
    }
}
