using System.Collections.Concurrent;

namespace MassTransitWorkflows.OrderApproval;

/// <summary>The warehouse, the payment gateway and the customer's inbox, in memory. The same fake as the Wolverine sample's</summary>
public class Storefront
{
    private readonly ConcurrentDictionary<string, int> _stock = new();

    public ConcurrentBag<string> BrokenStockUpdates { get; } = [];
    public ConcurrentQueue<(Guid OrderId, string Text)> Notifications { get; } = new();
    public ConcurrentQueue<Guid> ApprovalRequests { get; } = new();
    public ConcurrentBag<Guid> Payments { get; } = [];

    public void Stock(string item, int quantity) => _stock[item] = quantity;
    public int StockOf(string item) => _stock.GetValueOrDefault(item);

    public bool HasStock(string item, int quantity) => StockOf(item) >= quantity;

    public void UpdateStock(string item, int quantity)
    {
        if (BrokenStockUpdates.Contains(item)) throw new InvalidOperationException($"Stock for {item} could not be updated");
        Stock(item, StockOf(item) - quantity);
    }

    public string[] NotificationsFor(Guid orderId)
        => Notifications.Where(x => x.OrderId == orderId).Select(x => x.Text).ToArray();
}
