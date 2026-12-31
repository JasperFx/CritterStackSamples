namespace ShoppingCart.Specs.PriceChange;

// An automation: Price Changed comes in, the processor finds every cart that holds the product in Carts with Products,
// and issues one Archive Item per cart; each cart decides which of its items to archive (Understanding Eventsourcing,
// p.405-410). The trigger event is the act, the command it issues is a message sent, and the cart's events are caused.
[BobcatFeature("ArchiveItem")]
[BobcatSlice(SliceType = typeof(ArchiveItem))]
public class archive_item_feature(AppFixture app) : ShoppingCartSpec(app)
{
    // A cart with an item of a product, then the product's price goes from 9.90 to 10.90: Item Archived (p.256, p.406)
    [BobcatSpec(Rule = "When a product's price changes, it leaves every cart that holds it")]
    public async Task a_price_change_archives_the_product_in_a_cart_that_holds_it()
    {
        var theCart = Guid.CreateVersion7();
        var theItem = Guid.CreateVersion7();
        var theProduct = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 9.90m, theItem, theProduct));

        // Carts with Products is projected asynchronously, as the book's tracking processor is (p.404, p.411)
        await AfterAsyncDaemonsCatchUpAsync();

        await WhenReceived(new PriceChanged(theProduct, 9.90m, 10.90m));

        ThenMessageSent(new ArchiveItem(theCart, theProduct));
        ThenCaused(new ItemArchived(theCart, theItem));
    }

    // Two carts hold the product: it leaves both
    [BobcatSpec(Rule = "When a product's price changes, it leaves every cart that holds it")]
    public async Task a_price_change_reaches_every_cart_that_holds_the_product()
    {
        var firstCart = Guid.CreateVersion7();
        var firstItem = Guid.CreateVersion7();
        var secondCart = Guid.CreateVersion7();
        var secondItem = Guid.CreateVersion7();
        var theProduct = Guid.CreateVersion7();

        await GivenEvents<Cart>(firstCart,
            new CartCreated(firstCart),
            new ItemAdded(firstCart, "Cappuccino", "cappuccino.png", 9.90m, firstItem, theProduct));
        await GivenEventsOn<Cart>(secondCart,
            new CartCreated(secondCart),
            new ItemAdded(secondCart, "Cappuccino", "cappuccino.png", 9.90m, secondItem, theProduct));

        await AfterAsyncDaemonsCatchUpAsync();

        await WhenReceived(new PriceChanged(theProduct, 9.90m, 10.90m));

        ThenCaused(
            new ItemArchived(firstCart, firstItem),
            new ItemArchived(secondCart, secondItem));
    }

    // The pricing system's report is recorded, and the recorded Price Changed reaches the archive processor only because
    // Marten forwards it to Wolverine: the cart's item is archived in the same cascade
    [BobcatSpec(Rule = "When a product's price changes, it leaves every cart that holds it")]
    public async Task a_price_change_from_the_pricing_system_archives_the_item()
    {
        var theCart = Guid.CreateVersion7();
        var theItem = Guid.CreateVersion7();
        var theProduct = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 9.90m, theItem, theProduct));

        await AfterAsyncDaemonsCatchUpAsync();

        await WhenPublished(new ExternalPriceChanged(theProduct, 9.90m, 10.90m));

        ThenCaused(
            new PriceChanged(theProduct, 9.90m, 10.90m),
            new ItemArchived(theCart, theItem));
    }

    // An item of the product added and removed, then Archive Item for the product: nothing, and no error (p.410)
    [BobcatSpec(Rule = "An item that already left the cart is left alone")]
    public async Task an_item_that_already_left_the_cart_is_left_alone()
    {
        var theCart = Guid.CreateVersion7();
        var theItem = Guid.CreateVersion7();
        var theProduct = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 9.90m, theItem, theProduct),
            new ItemRemoved(theCart, theItem));

        await WhenReceived(new ArchiveItem(theCart, theProduct));

        ThenTheActSucceeded();
        ThenNoEvents();
    }
}
