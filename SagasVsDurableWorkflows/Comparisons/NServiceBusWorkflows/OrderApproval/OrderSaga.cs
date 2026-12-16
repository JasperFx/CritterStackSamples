namespace NServiceBusWorkflows.OrderApproval;

// The Wolverine sample's OrderApproval/Order.cs as an NServiceBus saga: reserve stock, ask a manager to approve a big
// order and wait for the answer or a timeout, take the payment, then update the stock. The manager's comments and the
// customer's cancel signal of the Wolverine version are left out of every port.

public record PlaceOrder(Guid OrderId, string Item, int Quantity, decimal TotalCost) : ICommand;

public record ReserveInventory(Guid OrderId, string Item, int Quantity) : ICommand;
public record InventoryChecked(Guid OrderId, bool Success) : IMessage;

public record RequestApproval(Guid OrderId, decimal TotalCost) : ICommand;
public record ManagerDecision(Guid OrderId, bool Approved, string Manager) : ICommand;

public record ProcessPayment(Guid OrderId, decimal TotalCost) : ICommand;
public record PaymentProcessed(Guid OrderId) : IMessage;

public record UpdateInventory(Guid OrderId, string Item, int Quantity) : ICommand;
public record InventoryUpdated(Guid OrderId) : IMessage;

public record NotifyCustomer(Guid OrderId, string Text) : ICommand;

// Timeout state. The delay is given where the timeout is requested
public class ApprovalTimedOut;

// NServiceBus doesn't tell a saga that a command it sent failed for good: after its retries the command goes to the
// error queue, and the saga waits forever. The usual answer is a watchdog timeout, which is this
public class InventoryUpdateOverdue;

// The saga's state is a separate class
public class OrderData : ContainSagaData
{
    public Guid OrderId { get; set; }
    public string Item { get; set; } = "";
    public int Quantity { get; set; }
    public decimal TotalCost { get; set; }
    public string Stage { get; set; } = "Received";
    public bool? Processed { get; set; }
}

public class OrderSaga : Saga<OrderData>,
    IAmStartedByMessages<PlaceOrder>,
    IHandleMessages<ManagerDecision>,
    IHandleMessages<InventoryChecked>,
    IHandleMessages<PaymentProcessed>,
    IHandleMessages<InventoryUpdated>,
    IHandleTimeouts<ApprovalTimedOut>,
    IHandleTimeouts<InventoryUpdateOverdue>
{
    public const decimal ApprovalThreshold = 50_000m;
    public static readonly TimeSpan ApprovalWindow = TimeSpan.FromDays(2);

    // How long the stock update may take, its retries included, before the order gives up on it
    public static readonly TimeSpan InventoryUpdateWindow = TimeSpan.FromMinutes(5);

    // Replies come back to the saga by a header, so only the messages from outside need mapping
    protected override void ConfigureHowToFindSaga(SagaPropertyMapper<OrderData> mapper)
        => mapper.MapSaga(saga => saga.OrderId)
            .ToMessage<PlaceOrder>(message => message.OrderId)
            .ToMessage<ManagerDecision>(message => message.OrderId);

    public async Task Handle(PlaceOrder message, IMessageHandlerContext context)
    {
        Data.Item = message.Item;
        Data.Quantity = message.Quantity;
        Data.TotalCost = message.TotalCost;

        await context.Send(new NotifyCustomer(Data.OrderId,
            $"Received order {Data.OrderId} for {Data.Quantity} {Data.Item} at {Data.TotalCost:C}"));
        await context.Send(new ReserveInventory(Data.OrderId, Data.Item, Data.Quantity));
    }

    public async Task Handle(InventoryChecked message, IMessageHandlerContext context)
    {
        if (!message.Success)
        {
            await finish(context, false, $"Insufficient inventory for {Data.Item}");
            return;
        }

        if (Data.TotalCost <= ApprovalThreshold)
        {
            await takePayment(context);
            return;
        }

        Data.Stage = "Waiting for approval";
        await context.Send(new RequestApproval(Data.OrderId, Data.TotalCost));
        await RequestTimeout<ApprovalTimedOut>(context, ApprovalWindow);
    }

    // An answer for an order that has already closed finds no saga, and NServiceBus logs it and drops it
    public async Task Handle(ManagerDecision message, IMessageHandlerContext context)
    {
        // A second answer, while the payment is under way, changes nothing
        if (Data.Stage != "Waiting for approval") return;

        if (message.Approved) await takePayment(context);
        else await finish(context, false, "Order was rejected by approver");
    }

    public Task Timeout(ApprovalTimedOut state, IMessageHandlerContext context)
        => Data.Stage == "Waiting for approval"
            ? finish(context, false, "Cancelling order because it didn't receive an approval")
            : Task.CompletedTask;

    public async Task Handle(PaymentProcessed message, IMessageHandlerContext context)
    {
        Data.Stage = "Updating inventory";
        await context.Send(new UpdateInventory(Data.OrderId, Data.Item, Data.Quantity));
        await RequestTimeout<InventoryUpdateOverdue>(context, InventoryUpdateWindow);
    }

    public Task Handle(InventoryUpdated message, IMessageHandlerContext context)
        => finish(context, true, $"Order {Data.OrderId} has completed!");

    // The watchdog can't know why the update failed: the exception is in the error queue, not here
    public Task Timeout(InventoryUpdateOverdue state, IMessageHandlerContext context)
        => Data.Stage == "Updating inventory"
            ? finish(context, false, $"Order {Data.OrderId} Failed! Details: the stock update did not complete")
            : Task.CompletedTask;

    private async Task takePayment(IMessageHandlerContext context)
    {
        Data.Stage = "Processing payment";
        await context.Send(new ProcessPayment(Data.OrderId, Data.TotalCost));
    }

    private async Task finish(IMessageHandlerContext context, bool processed, string text)
    {
        Data.Processed = processed;
        Data.Stage = processed ? "Completed" : "Failed";
        await context.Send(new NotifyCustomer(Data.OrderId, text));
        MarkAsComplete();
    }
}
