// Scaffolded by `scaffold --pending-specs` (WolverineFx.Bobcat.EventModel) from the declared Event Model, then filled
// in with the examples of the modeling conversation (MODELING.md, "Clear Cart"). It is yours now: nothing regenerates it.

namespace ShoppingCart.Specs.Items;

[BobcatFeature("ClearCart")]
[BobcatSlice(SliceType = typeof(ClearCart))]
public class clear_cart_feature(AppFixture app) : ShoppingCartHttpSpec(app)
{
    // An item added, then Clear Cart: Cart Cleared (Understanding Eventsourcing, p.223)
    [BobcatSpec(Rule = "A cart can be cleared at any time, even when it is empty")]
    public async Task a_customer_clears_a_cart_with_an_item()
    {
        var theCart = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 3.20m, Guid.CreateVersion7(), Guid.CreateVersion7()));

        await WhenPosted(new ClearCart(theCart), "/api/clear-cart");

        ThenEvents(new CartCleared(theCart));
    }

    // Clearing has no rules, and clearing an empty cart is fine "for now" (p.350)
    [BobcatSpec(Rule = "A cart can be cleared at any time, even when it is empty")]
    public async Task an_empty_cart_can_be_cleared()
    {
        var theCart = Guid.CreateVersion7();
        var theItem = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 3.20m, theItem, Guid.CreateVersion7()),
            new ItemRemoved(theCart, theItem));

        await WhenPosted(new ClearCart(theCart), "/api/clear-cart");

        ThenEvents(new CartCleared(theCart));
    }
}
