using Marten;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence;

namespace SagaFaults.Inventory;

// The inventory service. It knows nothing about orders or sagas: it reserves stock, and it fails when it cannot.

public class StockItem
{
    public string Id { get; set; } = null!; // the SKU
    public int Available { get; set; }
    public bool Backordered { get; set; }
    public bool Discontinued { get; set; }
}

public class Warehouse
{
    public const string Main = "main";
    public string Id { get; set; } = Main;
    public bool Offline { get; set; }
}

public static class Stock
{
    /// <summary>The stock item, if there is enough of it to take <paramref name="quantity" />. Throws when there is not</summary>
    public static async Task<StockItem> AvailableAsync(string sku, int quantity, IQuerySession session,
        CancellationToken cancellation)
    {
        var warehouse = await session.LoadAsync<Warehouse>(Warehouse.Main, cancellation);
        if (warehouse is { Offline: true }) throw new WarehouseOfflineException();

        var item = await session.LoadAsync<StockItem>(sku, cancellation);
        if (item is { Discontinued: true }) throw new DiscontinuedException(sku);
        if (item is { Backordered: true }) throw new BackorderedException(sku);
        if (item is null || item.Available < quantity) throw new OutOfStockException(sku);

        return item;
    }
}

// A-frame handlers: Load reads what the decision needs (and throws when there is none), Handle decides and returns the
// reply and the write. Wolverine commits the write and sends the reply in one transaction
public static class ReserveInventoryHandler
{
    public static Task<StockItem> LoadAsync(ReserveInventory command, IQuerySession session, CancellationToken cancellation)
        => Stock.AvailableAsync(command.Sku, command.Quantity, session, cancellation);

    public static (InventoryReserved, IStorageAction<StockItem>) Handle(ReserveInventory command, StockItem item)
    {
        item.Available -= command.Quantity;
        return (new InventoryReserved(command.Sku, command.Quantity), Storage.Update(item));
    }
}

public static class CheckStockHandler
{
    public static Task<StockItem> LoadAsync(CheckStock command, IQuerySession session, CancellationToken cancellation)
        => Stock.AvailableAsync(command.Sku, 1, session, cancellation);

    public static StockChecked Handle(CheckStock command, StockItem item) => new(command.Sku, item.Available);
}

// The inventory service's own audit of its faults, on the durable local "fault-audit" queue. Fault events are off in
// this service, so nothing reaches it: a fault the sender asked for goes only to the sender
public static class FaultAuditHandler
{
    public static void Handle(Fault<ReserveInventory> fault, ILogger<StockItem> logger)
        => logger.LogWarning("Reserving {Sku} failed: {Message}", fault.Message.Sku, fault.Exception.Message);
}

// ---- running it by hand: put stock on the shelf, take the warehouse offline ---------------------------------------------

public record StockLevel(int Available, bool Backordered = false, bool Discontinued = false);

public record WarehouseStatus(bool Offline);

public static class StockEndpoints
{
    [WolverinePut("/stock/{sku}")]
    public static IStorageAction<StockItem> PutStock(string sku, StockLevel level)
        => Storage.Store(new StockItem
        {
            Id = sku, Available = level.Available, Backordered = level.Backordered, Discontinued = level.Discontinued
        });

    [WolverineGet("/stock/{sku}")]
    public static StockItem GetStock([Entity("sku")] StockItem item) => item;

    [WolverinePut("/warehouse")]
    public static IStorageAction<Warehouse> PutWarehouse(WarehouseStatus status)
        => Storage.Store(new Warehouse { Offline = status.Offline });
}
