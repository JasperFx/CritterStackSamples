// Scaffolded by `scaffold --pending-specs` (WolverineFx.Bobcat.EventModel) from the declared Event Model, then filled
// in with the examples of the modeling conversation (MODELING.md, "Add Item"). It is yours now: nothing regenerates it.

namespace ShoppingCart.Specs.Items;

[BobcatFeature("AddItem")]
[BobcatSlice(SliceType = typeof(AddItem))]
public class add_item_feature(AppFixture app) : ShoppingCartHttpSpec(app)
{
    // Nothing yet, then Add Item: Cart Created, then Item Added (Understanding Eventsourcing, p.214 and p.260)
    [BobcatSpec(Rule = "A cart session starts with its first item")]
    public async Task the_first_item_starts_a_cart_session()
    {
        var theCart = Guid.CreateVersion7();
        var theItem = Guid.CreateVersion7();
        var theProduct = Guid.CreateVersion7();

        await WhenPosted(new AddItem(theCart, "Cappuccino", "cappuccino.png", 3.20m, theItem, theProduct), "/api/add-item");

        ThenEvents(
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 3.20m, theItem, theProduct));
    }

    // A cart that exists records only the new item: the session started with the first one
    [BobcatSpec(Rule = "A cart session starts with its first item")]
    public async Task a_second_item_joins_the_cart_session()
    {
        var theCart = Guid.CreateVersion7();
        var theItem = Guid.CreateVersion7();
        var theProduct = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Espresso", "espresso.png", 2.50m, Guid.CreateVersion7(), Guid.CreateVersion7()));

        await WhenPosted(new AddItem(theCart, "Cappuccino", "cappuccino.png", 3.20m, theItem, theProduct), "/api/add-item");

        ThenEvents(new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 3.20m, theItem, theProduct));
    }

    // Three items added, then Add Item: refused (p.210, p.317)
    [BobcatSpec(Rule = "A cart never holds more than three items")]
    public async Task the_cart_already_holds_three_items()
    {
        var theCart = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Espresso", "espresso.png", 2.50m, Guid.CreateVersion7(), Guid.CreateVersion7()),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 3.20m, Guid.CreateVersion7(), Guid.CreateVersion7()),
            new ItemAdded(theCart, "Croissant", "croissant.png", 1.90m, Guid.CreateVersion7(), Guid.CreateVersion7()));

        await WhenPosted(new AddItem(theCart, "Latte", "latte.png", 3.50m, Guid.CreateVersion7(), Guid.CreateVersion7()), "/api/add-item");

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "The cart already holds three items"));
        ThenNoEvents();
    }

    // The product's inventory is 0, then Add Item for it: refused (p.252)
    [BobcatSpec(Rule = "An item that is out of stock cannot be added")]
    public async Task the_product_is_out_of_stock()
    {
        var theProduct = Guid.CreateVersion7();

        // The decision reads the Inventories view (p.252), so the view is what is arranged
        await GivenReadModel(new Inventories { Id = theProduct, Inventory = 0 });

        await WhenPosted(new AddItem(Guid.CreateVersion7(), "Cappuccino", "cappuccino.png", 3.20m, Guid.CreateVersion7(), theProduct), "/api/add-item");

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "The product is out of stock"));
        ThenNoEvents();
    }
}
