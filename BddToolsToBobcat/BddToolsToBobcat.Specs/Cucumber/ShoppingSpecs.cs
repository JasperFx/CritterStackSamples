using BddToolsToBobcat.Cucumber;

namespace BddToolsToBobcat.Specs.Cucumber;

/// <summary>A <c>DocString</c>, a <c>DataTable</c> turned into objects, and a custom parameter type.</summary>
[BobcatFeature("Shopping")]
public class ShoppingSpecs
{
    private string _shoppingList = "";
    private Grocery[] _groceries = [];
    private decimal _result;

    [BobcatSpec]
    public void give_correct_change()
    {
        TheGroceries("""
            | name  | price |
            | milk  | 9     |
            | bread | 7     |
            | soap  | 5     |
            """);
        IPay(25);
        MyChangeIs(4);
    }

    [BobcatSpec]
    public void count_shopping_list_cost()
    {
        TheShoppingList("""
            milk
            bread
            coffee
            """);
        TheGroceries("""
            | name   | price |
            | milk   | 9     |
            | bread  | 7     |
            | coffee | 2     |
            | soap   | 5     |
            """);
        ICountTheShoppingPrice();
        ThePriceIs(18);
    }

    [Given("the following shopping list: {list}")]
    internal void TheShoppingList(string list) => _shoppingList = list;

    [Given("the following groceries")]
    internal void TheGroceries(StepTable groceries) => _groceries = TableRunner.BuildRows<Grocery>(groceries);

    [When("I pay {amount} USD")]
    internal void IPay(decimal amount) => _result = amount - _groceries.Sum(x => x.Price);

    [When("I count the shopping price")]
    internal void ICountTheShoppingPrice() => _result = new GroceryShop(_groceries).PriceOf(_shoppingList);

    [Then("my change should be {change}")]
    internal void MyChangeIs(decimal change) => SpecAssert.Check("change", _result, change);

    [Then("the price would be {price}")]
    internal void ThePriceIs(decimal price) => SpecAssert.Check("price", _result, price);
}
