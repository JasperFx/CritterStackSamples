namespace ShoppingCart.Inventory;

// The Inventory chapter: the inventory system reports how many of a product are in stock.

/// <summary>The inventory system's message: the current inventory of one product</summary>
public record ExternalInventoryChanged(Guid ProductId, int Inventory);

public record InventoryChanged(Guid ProductId, int Inventory);

/// <summary>A product's inventory, as the inventory system last reported it</summary>
public class Inventory
{
    public Guid Id { get; set; }
}

/// <summary>How many of a product are in stock, next to each item on the cart screen</summary>
public class Inventories
{
    public Guid Id { get; set; }
    public int Inventory { get; set; }
}
