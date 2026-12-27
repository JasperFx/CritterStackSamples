namespace BddToolsToBobcat.Cucumber;

public record Grocery(string Name, decimal Price);

public class GroceryShop(IEnumerable<Grocery> groceries)
{
    private readonly Dictionary<string, decimal> _prices = groceries.ToDictionary(x => x.Name, x => x.Price);

    /// <param name="shoppingList">One item per line</param>
    public decimal PriceOf(string shoppingList)
        => shoppingList.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Sum(item => _prices[item]);
}
