namespace BddToolsToBobcat.Specs.Gauge;

/// <summary>A Gauge data table at the top of a spec: the scenario runs once per row.</summary>
[BobcatFeature("Customer log out")]
public class CustomerLogOutSpecs
{
    private readonly BookStoreSteps _customer = new();

    [BobcatTheory]
    [BobcatExamples("""
        | name | email                | password |
        | John | john.doe@example.com | password |
        | Jane | jane.doe@example.com | password |
        """)]
    public void a_customer_must_be_able_to_log_out(string name, string email, string password)
    {
        _customer.GoToTheStore();
        _customer.SignUpAs(name, email, password);
        _customer.LogOut();
    }
}
