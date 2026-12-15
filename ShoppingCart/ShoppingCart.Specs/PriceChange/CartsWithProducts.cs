// Scaffolded by `scaffold --pending-specs` (WolverineFx.Bobcat.EventModel) from the declared Event Model, then filled
// in with the examples of the modeling conversation (MODELING.md, "Price Change"). It is yours now: nothing regenerates it.

namespace ShoppingCart.Specs.PriceChange;

[BobcatFeature("CartsWithProducts")]
[BobcatSlice(SliceType = typeof(CartsWithProducts))]
public class carts_with_products_feature(AppFixture app) : ShoppingCartSpec(app)
{
    // A cart with an item of a product: Carts with Products lists the cart for the product (Understanding
    // Eventsourcing, p.402)
    [BobcatSpec(Rule = "A cart is listed for a product while it holds an item of that product")]
    public async Task a_cart_is_listed_for_the_product_of_its_item()
    {
        var theCart = Guid.CreateVersion7();
        var theItem = Guid.CreateVersion7();
        var theProduct = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 3.20m, theItem, theProduct));

        await ThenReadModel<CartsWithProducts>(theCart, Specify<CartsWithProducts>()
            .With(x => x.Products, new List<CartProduct> { new(theItem, theProduct) }));
    }

    // Listed by Item Added, unlisted by Item Removed, Item Archived and Cart Cleared (p.262-263, p.395-401)
    [BobcatSpec(Rule = "A cart is listed for a product while it holds an item of that product")]
    public async Task a_cart_is_unlisted_once_the_product_left_it()
    {
        var theCart = Guid.CreateVersion7();
        var removed = Guid.CreateVersion7();
        var archived = Guid.CreateVersion7();
        var kept = Guid.CreateVersion7();
        var theProduct = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Espresso", "espresso.png", 2.50m, removed, Guid.CreateVersion7()),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 3.20m, archived, Guid.CreateVersion7()),
            new ItemAdded(theCart, "Croissant", "croissant.png", 1.90m, kept, theProduct),
            new ItemRemoved(theCart, removed),
            new ItemArchived(theCart, archived));

        await ThenReadModel<CartsWithProducts>(theCart, Specify<CartsWithProducts>()
            .With(x => x.Products, new List<CartProduct> { new(kept, theProduct) }));
    }

    // A cleared cart holds no product any more
    [BobcatSpec(Rule = "A cart is listed for a product while it holds an item of that product")]
    public async Task a_cleared_cart_is_listed_for_no_product()
    {
        var theCart = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 3.20m, Guid.CreateVersion7(), Guid.CreateVersion7()),
            new CartCleared(theCart));

        await ThenReadModel<CartsWithProducts>(theCart, Specify<CartsWithProducts>()
            .With(x => x.Products, new List<CartProduct>()));
    }
}
