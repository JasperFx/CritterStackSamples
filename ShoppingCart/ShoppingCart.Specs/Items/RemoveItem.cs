// Scaffolded by `scaffold --pending-specs` (WolverineFx.Bobcat.EventModel) from the declared Event Model, then filled
// in with the examples of the modeling conversation (MODELING.md, "Remove Item"). It is yours now: nothing regenerates it.

namespace ShoppingCart.Specs.Items;

[BobcatFeature("RemoveItem")]
[BobcatSlice(SliceType = typeof(RemoveItem))]
public class remove_item_feature(AppFixture app) : ShoppingCartHttpSpec(app)
{
    // An item added, then Remove Item: Item Removed (Understanding Eventsourcing, p.343)
    [BobcatSpec(Rule = "Only an item that is in the cart can be removed")]
    public async Task a_customer_removes_an_item_from_the_cart()
    {
        var theCart = Guid.CreateVersion7();
        var theItem = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 3.20m, theItem, Guid.CreateVersion7()));

        await WhenPosted(new RemoveItem(theCart, theItem), "/api/remove-item");

        ThenEvents(new ItemRemoved(theCart, theItem));
    }

    // An item added and removed, then Remove Item: refused, because the experts call it an error (p.345)
    [BobcatSpec(Rule = "Only an item that is in the cart can be removed")]
    public async Task the_item_is_not_in_the_cart()
    {
        var theCart = Guid.CreateVersion7();
        var theItem = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 3.20m, theItem, Guid.CreateVersion7()),
            new ItemRemoved(theCart, theItem));

        await WhenPosted(new RemoveItem(theCart, theItem), "/api/remove-item");

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "The item is not in the cart"));
        ThenNoEvents();
    }
}
