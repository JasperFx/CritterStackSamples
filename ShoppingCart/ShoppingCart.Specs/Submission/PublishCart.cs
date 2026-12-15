// Scaffolded by `scaffold --pending-specs` (WolverineFx.Bobcat.EventModel) from the declared Event Model, then filled
// in with the examples of the modeling conversation (MODELING.md, "Submitted Cart Data and Publish Cart"). It is yours
// now: nothing regenerates it.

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
}
