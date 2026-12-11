namespace NativeAotOrders.Orders;

public record OrderPlaced(Guid OrderId, string Customer, decimal Total);

public record OrderShipped(Guid OrderId);

/// <summary>
/// The order aggregate, snapshotted inline. Its Create and Apply methods are dispatched by code the JasperFx
/// source generator writes at compile time, so nothing here is found by reflection at runtime.
/// </summary>
public class Order
{
    public Guid Id { get; set; }
    public string Customer { get; set; } = "";
    public decimal Total { get; set; }
    public bool Shipped { get; set; }

    public static Order Create(OrderPlaced placed) =>
        new() { Id = placed.OrderId, Customer = placed.Customer, Total = placed.Total };

    public void Apply(OrderShipped _) => Shipped = true;
}
