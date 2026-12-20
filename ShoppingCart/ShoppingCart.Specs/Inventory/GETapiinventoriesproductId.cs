// Scaffolded by `scaffold --pending-specs` (WolverineFx.Bobcat.EventModel) from the declared Event Model, then filled
// in by hand. It is yours now: nothing regenerates it.

namespace ShoppingCart.Specs.Inventory;

[BobcatFeature("GET /api/inventories/{productId}")]
[BobcatSlice(SliceName = "GET /api/inventories/{productId}")]
public class get_api_inventories_product_id_feature(AppFixture app) : ShoppingCartHttpSpec(app)
{
    // The cart screen asks how many of a product are in stock: product 4711 has 17 (Understanding Eventsourcing,
    // p.247-249 and p.380)
    [BobcatSpec]
    public async Task the_cart_screen_shows_how_many_of_a_product_are_in_stock()
    {
        var theProduct = Guid.CreateVersion7(); // "4711" in the book

        await GivenEvents<Product>(theProduct, new InventoryChanged(theProduct, 17));

        // Inventories is projected asynchronously, as the book's tracking processor is (p.372-373)
        await AfterAsyncDaemonsCatchUpAsync();

        var inventory = await WhenReading<Inventories>("/api/inventories/{productId}", theProduct);

        ThenMatches(inventory, Specify<Inventories>().With(x => x.Inventory, 17));
        ThenNoEvents();
    }
}
