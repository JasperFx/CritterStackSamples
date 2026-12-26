namespace BddToolsToBobcat.Cucumber;

/// <summary>A reverse Polish calculator: numbers go on a stack, an operation takes the last two off.</summary>
public class RpnCalculator
{
    private readonly Stack<decimal> _entries = new();

    public decimal Value => _entries.Peek();

    public void Push(decimal number) => _entries.Push(number);

    public void Press(string operation)
    {
        var second = _entries.Pop();
        var first = _entries.Pop();

        _entries.Push(operation switch
        {
            "+" => first + second,
            "-" => first - second,
            "*" => first * second,
            "/" => first / second,
            _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, "Unknown operation")
        });
    }
}
