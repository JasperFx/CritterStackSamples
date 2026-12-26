using BddToolsToBobcat.Gauge;

namespace BddToolsToBobcat.Specs.Gauge;

/// <summary>
/// The store's steps. From <see cref="GoToTheStore"/> down they are Gauge's "concepts": a step made of other steps.
/// </summary>
public class BookStoreSteps
{
    private readonly BookStore _store = new();

    [Step("Sign up as {name} with email {email} and \"{password}\"")]
    public void SignUpAs(string name, string email, string password) => _store.SignUp(name, email, password);

    [Step("Log in as {name} and \"{password}\"")]
    public void LogInAs(string name, string password) => _store.LogIn(name, password);

    [Step("Show the log in status for user {name}")]
    public void ShowTheLogInStatusFor(string name) => SpecAssert.Check("name", _store.LoggedInAs, name);

    [Step("Option \"{option}\" should be available")]
    public void OptionIsAvailable(string option) => SpecAssert.Fact(_store.Links.Contains(option));

    [Step("Show a message \"{message}\"")]
    public void ShowAMessage(string message) => SpecAssert.Check("message", _store.Message, message);

    [Step("See items available for purchase")]
    public void SeeItemsForPurchase() => SpecAssert.Fact(_store.Books.Count > 0);

    [Step("Add item \"{item}\" to the cart")]
    public void AddItem(string item) => _store.AddToCart(item);

    [Step("Cart now contains {count} item(s)")]
    public void CartContains(int count) => SpecAssert.Check("count", _store.Cart.Count, count);

    [Step("Press \"Checkout\"")]
    public void PressCheckout() => _store.Checkout();

    [Step("Press \"Log out\"")]
    public void PressLogOut() => _store.LogOut();

    [Step("Go to the store website")]
    public void GoToTheStore() => OptionIsAvailable("Log in");

    [Step("Log in with customer name {name} and \"{password}\"")]
    public void LogInAsCustomer(string name, string password)
    {
        LogInAs(name, password);
        ShowTheLogInStatusFor(name);
        SeeItemsForPurchase();
    }

    [Step("Log out")]
    public void LogOut()
    {
        PressLogOut();
        ShowAMessage("You have been logged out.");
        OptionIsAvailable("Log in");
    }

    [Step("Checkout")]
    public void Checkout()
    {
        PressCheckout();
        ShowAMessage("Thank you for your purchase! We will ship it shortly!");
    }

    [Step("Add \"{item}\" and the cart will now contain {count} item(s)")]
    public void AddToCart(string item, int count)
    {
        AddItem(item);
        CartContains(count);
    }

    [Step("Place order for \"{item}\". The cart should now contain {count} item(s)")]
    public void PlaceOrder(string item, int count)
    {
        SeeItemsForPurchase();
        AddToCart(item, count);
        Checkout();
    }
}
