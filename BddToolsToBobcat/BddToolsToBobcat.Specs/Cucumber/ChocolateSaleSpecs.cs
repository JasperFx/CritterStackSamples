using BddToolsToBobcat.Cucumber;

namespace BddToolsToBobcat.Specs.Cucumber;

/// <summary>Gherkin's <c>Rule</c>: examples grouped by the business rule they illustrate.</summary>
[BobcatFeature("Chocolate sales")]
public class ChocolateSaleSpecs
{
    private const string EnoughMoney = "A sale cannot happen if the customer does not have enough money";
    private const string InStock = "A sale cannot happen if there is no stock";

    private int _money;
    private VendingMachine _machine = null!;
    private bool _sold;

    [BobcatSpec(Rule = EnoughMoney)]
    public void not_enough_money()
    {
        TheCustomerHas(100);
        ChocolateBarsInStock(1);
        TheCustomerTriesToBuyABarFor(125);
        TheSaleDoesNotHappen();
    }

    [BobcatSpec(Rule = EnoughMoney)]
    public void enough_money()
    {
        TheCustomerHas(100);
        ChocolateBarsInStock(1);
        TheCustomerTriesToBuyABarFor(75);
        TheSaleHappens();
    }

    [BobcatSpec(Rule = InStock)]
    public void no_chocolates_left()
    {
        TheCustomerHas(100);
        ChocolateBarsInStock(0);
        TheCustomerTriesToBuyABarFor(1);
        TheSaleDoesNotHappen();
    }

    [Given("the customer has {cents} cents")]
    internal void TheCustomerHas(int cents) => _money = cents;

    [Given("there are {bars} chocolate bars in stock")]
    internal void ChocolateBarsInStock(int bars) => _machine = new VendingMachine(bars);

    [When("the customer tries to buy a {price} cent chocolate bar")]
    internal void TheCustomerTriesToBuyABarFor(int price) => _sold = _machine.Buy(price, _money);

    [Then("the sale should happen")]
    internal void TheSaleHappens() => SpecAssert.Fact(_sold, "nothing was sold");

    [Then("the sale should not happen")]
    internal void TheSaleDoesNotHappen() => SpecAssert.Fact(!_sold, "a bar was sold");
}
