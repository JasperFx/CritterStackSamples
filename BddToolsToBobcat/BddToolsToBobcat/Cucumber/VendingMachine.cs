namespace BddToolsToBobcat.Cucumber;

/// <summary>Sells chocolate bars, one at a time, for cash.</summary>
public class VendingMachine(int bars)
{
    public int Bars { get; private set; } = bars;

    /// <returns>True when the bar was sold</returns>
    public bool Buy(int price, int money)
    {
        if (money < price || Bars == 0) return false;

        Bars--;
        return true;
    }
}
