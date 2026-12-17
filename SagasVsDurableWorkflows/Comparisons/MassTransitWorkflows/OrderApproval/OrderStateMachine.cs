namespace MassTransitWorkflows.OrderApproval;

// The Wolverine sample's OrderApproval/Order.cs as a MassTransit state machine saga: reserve stock, ask a manager to
// approve a big order and wait for the answer or a timeout, take the payment, then update the stock.

public record PlaceOrder(Guid OrderId, string Item, int Quantity, decimal TotalCost);

public record ReserveInventory(Guid OrderId, string Item, int Quantity);
public record InventoryChecked(Guid OrderId, bool Success);

public record RequestApproval(Guid OrderId, decimal TotalCost);
public record ManagerDecision(Guid OrderId, bool Approved, string Manager);
public record ApprovalTimedOut(Guid OrderId);

public record ProcessPayment(Guid OrderId, decimal TotalCost);
public record PaymentProcessed(Guid OrderId);

public record UpdateInventory(Guid OrderId, string Item, int Quantity);
public record InventoryUpdated(Guid OrderId);

public record NotifyCustomer(Guid OrderId, string Text);

// The approval window is a setting so a test can shrink it: MassTransit has no way to move time in a test
public class OrderSettings
{
    public TimeSpan ApprovalWindow { get; init; } = TimeSpan.FromDays(2);
}

// The saga's state is a separate class
public class OrderState : SagaStateMachineInstance
{
    public Guid CorrelationId { get; set; }
    public string CurrentState { get; set; } = "";
    public string Item { get; set; } = "";
    public int Quantity { get; set; }
    public decimal TotalCost { get; set; }
    public bool? Processed { get; set; }
    public Guid? ApprovalTimeoutTokenId { get; set; }
}

public class OrderStateMachine : MassTransitStateMachine<OrderState>
{
    public const decimal ApprovalThreshold = 50_000m;

    public State CheckingInventory { get; private set; } = null!;
    public State WaitingForApproval { get; private set; } = null!;
    public State ProcessingPayment { get; private set; } = null!;
    public State UpdatingInventory { get; private set; } = null!;

    // Not final states: the order is kept so its status can still be read, as the Wolverine version keeps it with
    // [RetainWhenCompleted]. MassTransit has no retention policy, so nothing removes it later
    public State Completed { get; private set; } = null!;
    public State Failed { get; private set; } = null!;

    public Event<PlaceOrder> OrderPlaced { get; private set; } = null!;
    public Event<InventoryChecked> StockChecked { get; private set; } = null!;
    public Event<ManagerDecision> ManagerDecided { get; private set; } = null!;
    public Event<PaymentProcessed> PaymentTaken { get; private set; } = null!;
    public Event<InventoryUpdated> StockUpdated { get; private set; } = null!;

    // The consumer's Fault<T>, published once its retries are used up
    public Event<Fault<UpdateInventory>> StockUpdateFailed { get; private set; } = null!;

    public Schedule<OrderState, ApprovalTimedOut> ApprovalTimeout { get; private set; } = null!;

    public OrderStateMachine(OrderSettings settings)
    {
        InstanceState(x => x.CurrentState);

        Event(() => OrderPlaced, x => x.CorrelateById(context => context.Message.OrderId));
        Event(() => StockChecked, x => x.CorrelateById(context => context.Message.OrderId));
        Event(() => ManagerDecided, x => x.CorrelateById(context => context.Message.OrderId));
        Event(() => PaymentTaken, x => x.CorrelateById(context => context.Message.OrderId));
        Event(() => StockUpdated, x => x.CorrelateById(context => context.Message.OrderId));
        Event(() => StockUpdateFailed, x => x.CorrelateById(context => context.Message.Message.OrderId));

        Schedule(() => ApprovalTimeout, x => x.ApprovalTimeoutTokenId, schedule =>
        {
            schedule.Delay = settings.ApprovalWindow;
            schedule.Received = x => x.CorrelateById(context => context.Message.OrderId);
        });

        // An answer for an order that has closed, or a second answer: dropped rather than faulted
        OnUnhandledEvent(context => context.Ignore());

        Initially(
            When(OrderPlaced)
                .Then(context =>
                {
                    context.Saga.Item = context.Message.Item;
                    context.Saga.Quantity = context.Message.Quantity;
                    context.Saga.TotalCost = context.Message.TotalCost;
                })
                .Publish(context => new NotifyCustomer(context.Saga.CorrelationId,
                    $"Received order {context.Saga.CorrelationId} for {context.Saga.Quantity} {context.Saga.Item} at {context.Saga.TotalCost:C}"))
                .Publish(context => new ReserveInventory(context.Saga.CorrelationId, context.Saga.Item, context.Saga.Quantity))
                .TransitionTo(CheckingInventory));

        During(CheckingInventory,
            When(StockChecked, context => !context.Message.Success)
                .Then(context => context.Saga.Processed = false)
                .Publish(context => new NotifyCustomer(context.Saga.CorrelationId, $"Insufficient inventory for {context.Saga.Item}"))
                .TransitionTo(Failed),
            When(StockChecked, context => context.Message.Success && context.Saga.TotalCost <= ApprovalThreshold)
                .Publish(context => new ProcessPayment(context.Saga.CorrelationId, context.Saga.TotalCost))
                .TransitionTo(ProcessingPayment),
            When(StockChecked, context => context.Message.Success && context.Saga.TotalCost > ApprovalThreshold)
                .Publish(context => new RequestApproval(context.Saga.CorrelationId, context.Saga.TotalCost))
                .Schedule(ApprovalTimeout, context => new ApprovalTimedOut(context.Saga.CorrelationId))
                .TransitionTo(WaitingForApproval));

        During(WaitingForApproval,
            When(ManagerDecided, context => context.Message.Approved)
                .Unschedule(ApprovalTimeout)
                .Publish(context => new ProcessPayment(context.Saga.CorrelationId, context.Saga.TotalCost))
                .TransitionTo(ProcessingPayment),
            When(ManagerDecided, context => !context.Message.Approved)
                .Unschedule(ApprovalTimeout)
                .Then(context => context.Saga.Processed = false)
                .Publish(context => new NotifyCustomer(context.Saga.CorrelationId, "Order was rejected by approver"))
                .TransitionTo(Failed),
            When(ApprovalTimeout.Received)
                .Then(context => context.Saga.Processed = false)
                .Publish(context => new NotifyCustomer(context.Saga.CorrelationId, "Cancelling order because it didn't receive an approval"))
                .TransitionTo(Failed));

        During(ProcessingPayment,
            When(PaymentTaken)
                .Publish(context => new UpdateInventory(context.Saga.CorrelationId, context.Saga.Item, context.Saga.Quantity))
                .TransitionTo(UpdatingInventory));

        During(UpdatingInventory,
            When(StockUpdated)
                .Then(context => context.Saga.Processed = true)
                .Publish(context => new NotifyCustomer(context.Saga.CorrelationId, $"Order {context.Saga.CorrelationId} has completed!"))
                .TransitionTo(Completed),
            When(StockUpdateFailed)
                .Then(context => context.Saga.Processed = false)
                .Publish(context => new NotifyCustomer(context.Saga.CorrelationId,
                    $"Order {context.Saga.CorrelationId} Failed! Details: {context.Message.Exceptions[0].Message}"))
                .TransitionTo(Failed));
    }
}

// The activities, as one consumer
public class StorefrontConsumer(Storefront store) :
    IConsumer<ReserveInventory>,
    IConsumer<RequestApproval>,
    IConsumer<ProcessPayment>,
    IConsumer<UpdateInventory>,
    IConsumer<NotifyCustomer>
{
    public Task Consume(ConsumeContext<ReserveInventory> context)
        => context.Publish(new InventoryChecked(context.Message.OrderId, store.HasStock(context.Message.Item, context.Message.Quantity)));

    public Task Consume(ConsumeContext<RequestApproval> context)
    {
        store.ApprovalRequests.Enqueue(context.Message.OrderId);
        return Task.CompletedTask;
    }

    public Task Consume(ConsumeContext<ProcessPayment> context)
    {
        store.Payments.Add(context.Message.OrderId);
        return context.Publish(new PaymentProcessed(context.Message.OrderId));
    }

    // Throws for a broken item: retried, then a Fault<UpdateInventory> is published, which the saga handles
    public Task Consume(ConsumeContext<UpdateInventory> context)
    {
        store.UpdateStock(context.Message.Item, context.Message.Quantity);
        return context.Publish(new InventoryUpdated(context.Message.OrderId));
    }

    public Task Consume(ConsumeContext<NotifyCustomer> context)
    {
        store.Notifications.Enqueue((context.Message.OrderId, context.Message.Text));
        return Task.CompletedTask;
    }
}
