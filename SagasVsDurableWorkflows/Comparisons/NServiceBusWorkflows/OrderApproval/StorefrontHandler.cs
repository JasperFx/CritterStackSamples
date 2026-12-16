namespace NServiceBusWorkflows.OrderApproval;

// The activities. Each replies to the saga that sent the command
public class StorefrontHandler(Storefront store) :
    IHandleMessages<ReserveInventory>,
    IHandleMessages<RequestApproval>,
    IHandleMessages<ProcessPayment>,
    IHandleMessages<UpdateInventory>,
    IHandleMessages<NotifyCustomer>
{
    public Task Handle(ReserveInventory message, IMessageHandlerContext context)
        => context.Reply(new InventoryChecked(message.OrderId, store.HasStock(message.Item, message.Quantity)));

    public Task Handle(RequestApproval message, IMessageHandlerContext context)
    {
        store.ApprovalRequests.Enqueue(message.OrderId);
        return Task.CompletedTask;
    }

    public Task Handle(ProcessPayment message, IMessageHandlerContext context)
    {
        store.Payments.Add(message.OrderId);
        return context.Reply(new PaymentProcessed(message.OrderId));
    }

    // Throws for a broken item. Recoverability retries it, then moves it to the error queue
    public Task Handle(UpdateInventory message, IMessageHandlerContext context)
    {
        store.UpdateStock(message.Item, message.Quantity);
        return context.Reply(new InventoryUpdated(message.OrderId));
    }

    public Task Handle(NotifyCustomer message, IMessageHandlerContext context)
    {
        store.Notifications.Enqueue((message.OrderId, message.Text));
        return Task.CompletedTask;
    }
}
