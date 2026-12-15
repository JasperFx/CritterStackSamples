// Scaffolded by `scaffold --pending-specs` (WolverineFx.Bobcat.EventModel) from the declared Event Model, then filled
// in with the examples of the modeling conversation (MODELING.md, "Submit Cart"). It is yours now: nothing regenerates it.

namespace ShoppingCart.Specs.Submission;

[BobcatFeature("SubmitCart")]
[BobcatSlice(SliceType = typeof(SubmitCart))]
public class submit_cart_feature(AppFixture app) : ShoppingCartHttpSpec(app)
{
    // An item added, then Submit Cart: Cart Submitted with the item's product and price, and the total
    // (Understanding Eventsourcing, p.229)
    [BobcatSpec(Rule = "The total is the sum of the item prices when the cart is submitted")]
    public async Task a_customer_submits_a_cart_with_an_item()
    {
        var theCart = Guid.CreateVersion7();
        var theProduct = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 9.99m, Guid.CreateVersion7(), theProduct));

        await WhenPosted(new SubmitCart(theCart), "/api/submit-cart");

        ThenEvents(new CartSubmitted(theCart, [new OrderedProduct(theProduct, 9.99m)], 9.99m));
    }

    // Two items: both products are ordered, at the prices they were added for
    [BobcatSpec(Rule = "The total is the sum of the item prices when the cart is submitted")]
    public async Task every_item_in_the_cart_is_ordered()
    {
        var theCart = Guid.CreateVersion7();
        var espresso = Guid.CreateVersion7();
        var croissant = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Espresso", "espresso.png", 2.50m, Guid.CreateVersion7(), espresso),
            new ItemAdded(theCart, "Croissant", "croissant.png", 1.90m, Guid.CreateVersion7(), croissant));

        await WhenPosted(new SubmitCart(theCart), "/api/submit-cart");

        ThenEvents(new CartSubmitted(theCart, [new OrderedProduct(espresso, 2.50m), new OrderedProduct(croissant, 1.90m)], 4.40m));
    }

    // No items, then Submit Cart: refused, "we should not submit an empty cart" (p.230)
    [BobcatSpec(Rule = "An empty cart cannot be submitted")]
    public async Task the_cart_is_empty()
    {
        var theCart = Guid.CreateVersion7();
        var theItem = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 9.99m, theItem, Guid.CreateVersion7()),
            new ItemRemoved(theCart, theItem));

        await WhenPosted(new SubmitCart(theCart), "/api/submit-cart");

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "The cart is empty"));
        ThenNoEvents();
    }

    // Submitted once, then Submit Cart: refused (p.425)
    [BobcatSpec(Rule = "A cart is submitted only once")]
    public async Task the_cart_was_already_submitted()
    {
        var theCart = Guid.CreateVersion7();
        var theProduct = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 9.99m, Guid.CreateVersion7(), theProduct),
            new CartSubmitted(theCart, [new OrderedProduct(theProduct, 9.99m)], 9.99m));

        await WhenPosted(new SubmitCart(theCart), "/api/submit-cart");

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "The cart was already submitted"));
        ThenNoEvents();
    }

    // An item of a product added, then the product's inventory goes to 0, then Submit Cart: refused (p.253)
    [BobcatSpec(Rule = "A cart with an item that is out of stock cannot be submitted")]
    public async Task the_cart_holds_an_item_that_is_out_of_stock()
    {
        var theCart = Guid.CreateVersion7();
        var theProduct = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 9.99m, Guid.CreateVersion7(), theProduct));

        // The decision reads the Inventories view (p.253), so the view is what is arranged
        await GivenReadModel(new Inventories { Id = theProduct, Inventory = 0 });

        await WhenPosted(new SubmitCart(theCart), "/api/submit-cart");

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "The cart holds an item that is out of stock"));
        ThenNoEvents();
    }
}
