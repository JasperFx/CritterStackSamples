// Scaffolded by `scaffold --pending-specs` (WolverineFx.Bobcat.EventModel) from the declared Event Model, then filled
// in with the examples of the modeling conversation (MODELING.md, "Inventory"). It is yours now: nothing regenerates it.

namespace ShoppingCart.Specs.Inventory;

[BobcatFeature("Inventories")]
[BobcatSlice(SliceType = typeof(Inventories))]
public class inventories_slice(AppFixture app) : ShoppingCartSpec(app)
{
    // Inventory Changed for a product at 0: Inventories shows the product at 0 (Understanding Eventsourcing, p.252)
    [BobcatSpec(Rule = "A product's latest inventory report replaces the one before")]
    public async Task a_product_reported_at_zero_is_shown_at_zero()
    {
        var theProduct = Guid.CreateVersion7();

        await GivenEvents<Product>(theProduct, new InventoryChanged(theProduct, 0));

        await ThenReadModel<Inventories>(theProduct, Specify<Inventories>().With(x => x.Inventory, 0));
    }

    // The inventory system reports the current inventory, not a change, so the latest report wins (p.358, p.372)
    [BobcatSpec(Rule = "A product's latest inventory report replaces the one before")]
    public async Task the_latest_report_replaces_the_one_before()
    {
        var theProduct = Guid.CreateVersion7();

        await GivenEvents<Product>(theProduct,
            new InventoryChanged(theProduct, 17),
            new InventoryChanged(theProduct, 0));

        await ThenReadModel<Inventories>(theProduct, Specify<Inventories>().With(x => x.Inventory, 0));
    }
}
