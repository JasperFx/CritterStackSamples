namespace ServerlessWithOutbox.Orders;

public class Order
{
    public Guid Id { get; set; }
    public string Sku { get; set; } = "";
    public int Quantity { get; set; }

    /// <summary>Set by the handler of the OrderPlaced message that comes back from Pub/Sub by push</summary>
    public bool Confirmed { get; set; }

    /// <summary>Set by a message this application handles itself, which runs at the durability pass</summary>
    public bool Audited { get; set; }
}
