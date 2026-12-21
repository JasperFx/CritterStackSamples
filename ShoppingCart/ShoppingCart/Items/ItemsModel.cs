using JasperFx.Events.EventModeling;
using ShoppingCart.Inventory;
using ShoppingCart.PriceChange;

namespace ShoppingCart.Items;

/// <summary>
/// The Items chapter of the cart (Understanding Eventsourcing, ch. 11 to 14, with the inventory rule from ch. 16)
/// </summary>
public class ItemsModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InDomain("Cart").InChapter("Items");

        model.Command<AddItem>()
            .Actor("Customer").FromScreen("Cart")
            .TriggeredBy("Add an item", TriggerKind.Human)
            .Against<Cart>()
            .Reads<Inventories>()
            .Emits<CartCreated>()
            .Emits<ItemAdded>()
            .Rule("A cart session starts with its first item")
            .Rule("A cart never holds more than three items")
            .Refuses("The cart already holds three items")
            .Rule("An item that is out of stock cannot be added")
            .Refuses("The product is out of stock")
            .Question("Do three items mean three cart lines or three units? The cart screen has a quantity selector, but no event carries a quantity (ch. 12)")
            .Question("What happens when the same product is added twice?")
            .Question("Where does an item's price come from: the cart screen, as in the book's code, or the pricing system?")
            .Question("Can a product be added that the inventory system has never reported?")
            .Question("Can items be added to a cart that was already submitted?");

        model.Command<RemoveItem>()
            .Actor("Customer").FromScreen("Cart")
            .TriggeredBy("Remove an item", TriggerKind.Human)
            .Against<Cart>()
            .Emits<ItemRemoved>()
            .Rule("Only an item that is in the cart can be removed")
            .Refuses("The item is not in the cart")
            .Question("Can items be removed from a cart that was already submitted?");

        model.Command<ClearCart>()
            .Actor("Customer").FromScreen("Cart")
            .TriggeredBy("Clear the cart", TriggerKind.Human)
            .Against<Cart>()
            .Emits<CartCleared>()
            .Rule("A cart can be cleared at any time, even when it is empty")
            .Question("Can a cart be cleared that never had an item?")
            .Question("Can a cart be cleared after it was submitted?");

        model.View<CartItems>()
            .From<CartCreated>()
            .From<ItemAdded>()
            .From<ItemRemoved>()
            .From<CartCleared>()
            .From<ItemArchived>()
            .Rule("The total is the sum of the prices of the items in the cart")
            .Rule("A removed, cleared or archived item is no longer shown")
            .Rule("An item that goes out of stock stays in the cart")
            .Question("How is the customer told that the cart holds an item that is out of stock? Only a hint on the cart screen is drawn (ch. 16)");

        // The item list and its total are gathered from the items added, not copied field by field
        model.Shape<CartItems>()
            .Field("Items").Many().From<ItemAdded>(x => x.ItemId)
            .Field("TotalPrice").From<ItemAdded>(x => x.Price);

        model.Query<CartItems>("GET /api/carts/{cartId}")
            .Actor("Customer").FromScreen("Cart")
            .TriggeredBy("Open the cart", TriggerKind.Human);
    }
}
