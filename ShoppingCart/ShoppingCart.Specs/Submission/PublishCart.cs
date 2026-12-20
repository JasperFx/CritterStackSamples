namespace ShoppingCart.Specs.Submission;

// An automation: Cart Submitted comes in, the processor reads the cart's Submitted Cart Data and issues Publish Cart;
// the cart then sends the whole cart to the order system through the Kafka topic `published_carts`
// (Understanding Eventsourcing, p.232-240 and ch. 27)
[BobcatFeature("PublishCart")]
[BobcatSlice(SliceType = typeof(PublishCart))]
public class publish_cart_feature(AppFixture app) : ShoppingCartSpec(app)
{
    // An item added and the cart submitted, then Publish Cart: External Cart Published to the order system, and Cart
    // Published (p.238-240, p.434)
    [BobcatSpec(Rule = "The order system receives the whole cart, not the cart's events")]
    public async Task a_submitted_cart_is_published_to_the_order_system()
    {
        var theCart = Guid.CreateVersion7();
        var theProduct = Guid.CreateVersion7();
        var submitted = new CartSubmitted(theCart, [new OrderedProduct(theProduct, 9.99m)], 9.99m);

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 9.99m, Guid.CreateVersion7(), theProduct),
            submitted);

        await WhenReceived(submitted);

        ThenMessageSent(new PublishCart(theCart, [new OrderedProduct(theProduct, 9.99m)], 9.99m));
        ThenMessageSent(new ExternalCartPublished(theCart, [new OrderedProduct(theProduct, 9.99m)], 9.99m));
        ThenCaused(new CartPublished(theCart));
    }

    // An item added, the cart not submitted, then Publish Cart: Cart Publication Failed, so the business can help the
    // customer at once, and nothing goes to the order system (p.438-441)
    [BobcatSpec(Rule = "A cart that was not submitted is not published, and the failure is recorded for the business to follow up")]
    public async Task a_cart_that_was_not_submitted_is_not_published()
    {
        var theCart = Guid.CreateVersion7();
        var theProduct = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 9.99m, Guid.CreateVersion7(), theProduct));

        await WhenReceived(new PublishCart(theCart, [new OrderedProduct(theProduct, 9.99m)], 9.99m));

        ThenEvents(new CartPublicationFailed(theCart));
        ThenNoMessageSent<ExternalCartPublished>();
    }

    // The cart already went to the order system, then Publish Cart again, as a redelivery would bring it: nothing is
    // recorded and nothing is sent a second time
    [BobcatSpec(Rule = "A cart is published only once")]
    public async Task a_cart_that_was_already_published_is_not_published_again()
    {
        var theCart = Guid.CreateVersion7();
        var theProduct = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 9.99m, Guid.CreateVersion7(), theProduct),
            new CartSubmitted(theCart, [new OrderedProduct(theProduct, 9.99m)], 9.99m),
            new CartPublished(theCart));

        await WhenReceived(new PublishCart(theCart, [new OrderedProduct(theProduct, 9.99m)], 9.99m));

        ThenTheActSucceeded();
        ThenNoEvents();
        ThenNoMessageSent<ExternalCartPublished>();
    }
}

// The whole path from the customer's "Order now": Submit Cart records Cart Submitted, Marten forwards it to the cart
// publisher, and the cart goes to the order system in the same cascade
[BobcatFeature("PublishCart from Submit Cart")]
[BobcatSlice(SliceType = typeof(PublishCart))]
public class publish_cart_from_submit_cart_feature(AppFixture app) : ShoppingCartHttpSpec(app)
{
    [BobcatSpec(Rule = "The order system receives the whole cart, not the cart's events")]
    public async Task a_cart_the_customer_submits_is_published_to_the_order_system()
    {
        var theCart = Guid.CreateVersion7();
        var theProduct = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 9.99m, Guid.CreateVersion7(), theProduct));

        await WhenPosted(new SubmitCart(theCart), "/api/submit-cart");

        ThenEvents(new CartSubmitted(theCart, [new OrderedProduct(theProduct, 9.99m)], 9.99m));
        ThenCaused(new CartPublished(theCart));
        ThenMessageSent(new ExternalCartPublished(theCart, [new OrderedProduct(theProduct, 9.99m)], 9.99m));
    }
}
