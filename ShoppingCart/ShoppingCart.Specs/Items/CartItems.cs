// Scaffolded by `scaffold --pending-specs` (WolverineFx.Bobcat.EventModel) from the declared Event Model, then filled
// in with the examples of the modeling conversation (MODELING.md, "Cart Items"). It is yours now: nothing regenerates it.
//
// Cart Items is a live view, as the book's "live report" is (Understanding Eventsourcing, p.328 and p.336-337): it is
// folded from the cart's events when it is read, so the specifications read it with ThenSingleReadModel, which goes
// through FetchLatest, rather than ThenReadModel, which loads a stored document.

namespace ShoppingCart.Specs.Items;

[BobcatFeature("CartItems")]
[BobcatSlice(SliceType = typeof(CartItems))]
public class cart_items_feature(AppFixture app) : ShoppingCartSpec(app)
{
    // An item at 5: one item, total 5 (p.212)
    [BobcatSpec(Rule = "The total is the sum of the prices of the items in the cart")]
    public async Task the_cart_shows_its_item_and_the_total()
    {
        var theCart = Guid.CreateVersion7();
        var theItem = Guid.CreateVersion7();
        var theProduct = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 5m, theItem, theProduct));

        await ThenSingleReadModel<CartItems>(Specify<CartItems>()
            .With(x => x.Items, new List<CartItem> { new(theItem, theProduct, "Cappuccino", "cappuccino.png", 5m) })
            .With(x => x.TotalPrice, 5m));
    }

    // Two items: the total is their sum
    [BobcatSpec(Rule = "The total is the sum of the prices of the items in the cart")]
    public async Task the_total_adds_up_every_item_in_the_cart()
    {
        var theCart = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 5m, Guid.CreateVersion7(), Guid.CreateVersion7()),
            new ItemAdded(theCart, "Croissant", "croissant.png", 9.99m, Guid.CreateVersion7(), Guid.CreateVersion7()));

        await ThenSingleReadModel<CartItems>(Specify<CartItems>().With(x => x.TotalPrice, 14.99m));
    }

    // An item added and removed: no items, total 0 (p.212)
    [BobcatSpec(Rule = "A removed, cleared or archived item is no longer shown")]
    public async Task a_removed_item_is_no_longer_shown()
    {
        var theCart = Guid.CreateVersion7();
        var theItem = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 5m, theItem, Guid.CreateVersion7()),
            new ItemRemoved(theCart, theItem));

        await ThenSingleReadModel<CartItems>(Specify<CartItems>()
            .With(x => x.Items, new List<CartItem>())
            .With(x => x.TotalPrice, 0m));
    }

    // An item at 9.99, then the cart cleared: no items (p.225)
    [BobcatSpec(Rule = "A removed, cleared or archived item is no longer shown")]
    public async Task a_cleared_cart_shows_no_items()
    {
        var theCart = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "my description", "image.png", 9.99m, Guid.CreateVersion7(), Guid.CreateVersion7()),
            new CartCleared(theCart));

        await ThenSingleReadModel<CartItems>(Specify<CartItems>()
            .With(x => x.Items, new List<CartItem>())
            .With(x => x.TotalPrice, 0m));
    }

    // An item whose product's price changed is archived, and leaves the cart (p.266)
    [BobcatSpec(Rule = "A removed, cleared or archived item is no longer shown")]
    public async Task an_archived_item_is_no_longer_shown()
    {
        var theCart = Guid.CreateVersion7();
        var theItem = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 9.90m, theItem, Guid.CreateVersion7()),
            new ItemArchived(theCart, theItem));

        await ThenSingleReadModel<CartItems>(Specify<CartItems>()
            .With(x => x.Items, new List<CartItem>())
            .With(x => x.TotalPrice, 0m));
    }

    // An item added, then its product's inventory changes to 0: the item is still there (p.251)
    [BobcatSpec(Rule = "An item that goes out of stock stays in the cart")]
    public async Task an_item_that_goes_out_of_stock_stays_in_the_cart()
    {
        var theCart = Guid.CreateVersion7();
        var theItem = Guid.CreateVersion7();
        var theProduct = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 5m, theItem, theProduct));
        await GivenEventsOn<Product>(theProduct, new InventoryChanged(theProduct, 0));

        await ThenSingleReadModel<CartItems>(Specify<CartItems>()
            .With(x => x.Items, new List<CartItem> { new(theItem, theProduct, "Cappuccino", "cappuccino.png", 5m) }));
    }
}
