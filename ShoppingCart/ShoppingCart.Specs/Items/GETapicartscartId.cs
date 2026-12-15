// Scaffolded by `scaffold --pending-specs` (WolverineFx.Bobcat.EventModel) from the declared Event Model, then filled
// in by hand. It is yours now: nothing regenerates it.

namespace ShoppingCart.Specs.Items;

[BobcatFeature("GET /api/carts/{cartId}")]
[BobcatSlice(SliceName = "GET /api/carts/{cartId}")]
public class get_api_carts_cart_id_feature(AppFixture app) : ShoppingCartHttpSpec(app)
{
    // The customer opens the cart and sees its items and their total (Understanding Eventsourcing, p.186 and p.192)
    [BobcatSpec]
    public async Task the_customer_opens_the_cart()
    {
        var theCart = Guid.CreateVersion7();
        var theItem = Guid.CreateVersion7();
        var theProduct = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 5m, theItem, theProduct));

        var cart = await WhenReading<CartItems>("/api/carts/{cartId}", theCart);

        ThenMatches(cart, Specify<CartItems>()
            .With(x => x.Items, new List<CartItem> { new(theItem, theProduct, "Cappuccino", "cappuccino.png", 5m) })
            .With(x => x.TotalPrice, 5m));
        ThenNoEvents();
    }

    // A cart nobody started has nothing to show
    [BobcatSpec]
    public async Task a_cart_nobody_started_is_not_found()
    {
        await WhenReading<CartItems>("/api/carts/{cartId}", Guid.CreateVersion7());

        ThenNotFound();
    }
}
