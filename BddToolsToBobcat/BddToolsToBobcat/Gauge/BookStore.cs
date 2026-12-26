namespace BddToolsToBobcat.Gauge;

/// <summary>
/// A web shop reduced to what its customer sees: which links are on the page, the last message, who is
/// logged in and what is in the cart. The cart belongs to the customer, so it survives a log out. It
/// opens with one customer, as the demo shop behind Gauge's example does.
/// </summary>
public class BookStore
{
    private readonly Dictionary<string, Customer> _customers = new()
    {
        ["ScroogeMcduck"] = new Customer("ScroogeMcduck", "scrooge@example.com", "password")
    };

    private Customer? _current;

    public IReadOnlyList<string> Books { get; } =
        ["Beginning Ruby: From Novice to Professional", "The Well-Grounded Rubyist"];

    public string Message { get; private set; } = "";

    public string? LoggedInAs => _current?.Name;

    public IReadOnlyList<string> Links => _current == null ? ["Log in", "Sign up"] : ["Log out", "Cart"];

    public IReadOnlyList<string> Cart => _current?.Cart ?? [];

    public void SignUp(string name, string email, string password)
    {
        _customers[name] = _current = new Customer(name, email, password);
        Message = "Thank you for signing up! You are now logged in.";
    }

    public void LogIn(string name, string password)
    {
        if (!_customers.TryGetValue(name, out var customer) || customer.Password != password)
        {
            Message = "Unknown user name or password.";
            return;
        }

        _current = customer;
        Message = "You are now logged in.";
    }

    public void LogOut()
    {
        _current = null;
        Message = "You have been logged out.";
    }

    public void AddToCart(string book) => current().Cart.Add(book);

    public void Checkout()
    {
        current().Cart.Clear();
        Message = "Thank you for your purchase! We will ship it shortly!";
    }

    public IReadOnlyList<Customer> FindCustomers(string name)
        => _customers.Values.Where(x => x.Name.Contains(name, StringComparison.OrdinalIgnoreCase)).ToList();

    private Customer current() => _current ?? throw new InvalidOperationException("Log in first");
}

public record Customer(string Name, string Email, string Password)
{
    public List<string> Cart { get; } = [];
}
