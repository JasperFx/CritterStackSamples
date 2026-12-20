// Scaffolded by `scaffold --pending-specs` (WolverineFx.Bobcat.EventModel) from the declared Event Model, then filled
// in with the examples of the modeling conversation (MODELING.md, "Submitted Cart Data and Publish Cart"). It is yours
// now: nothing regenerates it.

namespace ShoppingCart.Specs.Submission;

[BobcatFeature("SubmittedCartData")]
[BobcatSlice(SliceType = typeof(SubmittedCartData))]
public class submitted_cart_data_feature(AppFixture app) : ShoppingCartSpec(app)
{
    // An item added and the cart submitted: Submitted Cart Data holds the cart (Understanding Eventsourcing, p.233)
    [BobcatSpec]
    public async Task a_submitted_cart_is_kept_with_its_products_and_total()
    {
        var theCart = Guid.CreateVersion7();
        var theProduct = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 9.99m, Guid.CreateVersion7(), theProduct),
            new CartSubmitted(theCart, [new OrderedProduct(theProduct, 9.99m)], 9.99m));

        await ThenReadModel<SubmittedCartData>(theCart, Specify<SubmittedCartData>()
            .With(x => x.OrderedProducts, new List<OrderedProduct> { new(theProduct, 9.99m) })
            .With(x => x.TotalPrice, 9.99m));
    }

    // A cart that was never submitted is not in it
    [BobcatSpec]
    public async Task a_cart_that_was_not_submitted_is_not_in_it()
    {
        var theCart = Guid.CreateVersion7();

        await GivenEvents<Cart>(theCart,
            new CartCreated(theCart),
            new ItemAdded(theCart, "Cappuccino", "cappuccino.png", 9.99m, Guid.CreateVersion7(), Guid.CreateVersion7()));

        await ThenNoReadModel<SubmittedCartData>(theCart);
    }
}
