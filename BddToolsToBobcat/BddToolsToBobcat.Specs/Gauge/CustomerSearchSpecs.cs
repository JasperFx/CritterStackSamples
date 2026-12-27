using BddToolsToBobcat.Gauge;

namespace BddToolsToBobcat.Specs.Gauge;

/// <summary>Gauge's <c>&lt;table:file.csv&gt;</c> parameter: a step reads its table from a CSV file.</summary>
[BobcatFeature("Customers")]
public class CustomerSearchSpecs
{
    private readonly BookStore _store = new();

    [BobcatSpec]
    public async Task verify_a_bunch_of_customers()
    {
        TheCustomers("DonaldDuck", "DaisyDuck");
        await EveryCustomerIsFound(Csv.Read("Gauge/customers.csv"));
    }

    [Given("{names} signed up too")]
    internal void TheCustomers(params string[] names)
    {
        foreach (var name in names) _store.SignUp(name, $"{name}@example.com", "password");
    }

    [Then("searching finds every one of these customers")]
    internal Task EveryCustomerIsFound(StepTable customers) => TableRunner.Run(this, nameof(search), customers);

    private void search(string users)
        => SpecAssert.Fact(_store.FindCustomers(users).Any(x => x.Name == users), $"{users} is not listed");
}
