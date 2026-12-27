using BddToolsToBobcat.Cucumber;

namespace BddToolsToBobcat.Specs.Cucumber;

/// <summary>A <c>Background</c>, and a <c>Scenario Outline</c> with two named <c>Examples</c> tables.</summary>
[BobcatFeature("Basic arithmetic")]
public class CalculatorSpecs
{
    private RpnCalculator _calculator = null!;

    [BobcatTheory]
    [BobcatExamples("""
        | a | b | sum |
        | 4 | 5 | 9   |
        | 4 | 7 | 11  |
        """)]
    public void addition(int a, int b, int sum)
    {
        ACalculatorIJustTurnedOn();
        IAdd(a, b);
        TheResultIs(sum);
    }

    [BobcatTheory]
    [BobcatExamples("""
        | a | b | sum |
        | 1 | 2 | 8   |
        | 2 | 3 | 10  |
        """, Traits = ["Examples", "Single digits"])]
    [BobcatExamples("""
        | a  | b  | sum |
        | 10 | 20 | 35  |
        | 20 | 30 | 55  |
        """, Traits = ["Examples", "Double digits"])]
    public async Task many_additions(int a, int b, int sum)
    {
        ACalculatorIJustTurnedOn();
        await ThePreviousEntries("""
            | first | second | operation |
            | 1     | 1      | +         |
            | 2     | 1      | +         |
            """);
        IPress("+");
        IAdd(a, b);
        IPress("+");
        TheResultIs(sum);
    }

    [Given("a calculator I just turned on")]
    internal void ACalculatorIJustTurnedOn() => _calculator = new RpnCalculator();

    [Given("the previous entries")]
    internal Task ThePreviousEntries(StepTable entries) => TableRunner.Run(this, nameof(enter), entries);

    [When("I add {a} and {b}")]
    internal void IAdd(int a, int b) => enter(a, b, "+");

    [When("I press {key}")]
    internal void IPress(string key) => _calculator.Press(key);

    [Then("the result is {sum}")]
    internal void TheResultIs(int sum) => SpecAssert.Check("sum", _calculator.Value, sum);

    private void enter(int first, int second, string operation)
    {
        _calculator.Push(first);
        _calculator.Push(second);
        _calculator.Press(operation);
    }
}
