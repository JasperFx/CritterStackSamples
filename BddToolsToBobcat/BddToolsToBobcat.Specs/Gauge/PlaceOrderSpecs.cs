namespace BddToolsToBobcat.Specs.Gauge;

/// <summary>Gauge "concepts": steps made of steps, and concepts made of concepts.</summary>
[BobcatFeature("Place an order")]
[Trait("Tag", "customer")]
public class PlaceOrderSpecs
{
    private const string Ruby = "Beginning Ruby: From Novice to Professional";
    private const string Rubyist = "The Well-Grounded Rubyist";

    private readonly BookStoreSteps _customer = new();

    [BobcatSpec]
    public void buy_a_book()
    {
        _customer.GoToTheStore();
        _customer.LogInAsCustomer("ScroogeMcduck", "password");
        _customer.PlaceOrder(Ruby, count: 1);
        _customer.LogOut();
    }

    [BobcatSpec]
    public void cart_retains_items_until_the_order_is_placed()
    {
        _customer.GoToTheStore();
        _customer.LogInAsCustomer("ScroogeMcduck", "password");
        _customer.AddToCart(Ruby, count: 1);
        _customer.LogOut();

        _customer.LogInAsCustomer("ScroogeMcduck", "password");
        _customer.AddToCart(Rubyist, count: 2);
        _customer.LogOut();
    }
}
