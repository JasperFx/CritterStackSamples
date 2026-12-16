using Akka.Actor;

namespace AkkaWorkflows.OrderApproval;

// The Wolverine sample's OrderApproval/Order.cs as an Akka.NET persistent actor: reserve stock, ask a manager to approve
// a big order and wait for the answer or a timeout, take the payment, then update the stock.

/// <summary>Every message for an order names it, so the region can find the order's actor</summary>
public interface IOrderMessage
{
    Guid OrderId { get; }
}

public record PlaceOrder(Guid OrderId, string Item, int Quantity, decimal TotalCost) : IOrderMessage;

public record ReserveInventory(Guid OrderId, string Item, int Quantity);
public record InventoryChecked(Guid OrderId, bool Success) : IOrderMessage;

public record RequestApproval(Guid OrderId, decimal TotalCost);
public record ManagerDecision(Guid OrderId, bool Approved, string Manager) : IOrderMessage;
public record ApprovalTimedOut(Guid OrderId) : IOrderMessage;

public record ProcessPayment(Guid OrderId, decimal TotalCost);
public record PaymentProcessed(Guid OrderId) : IOrderMessage;

public record UpdateInventory(Guid OrderId, string Item, int Quantity);
public record InventoryUpdated(Guid OrderId) : IOrderMessage;

// Akka.NET doesn't retry a message: an exception restarts the actor and the message is gone. So the storefront tells
// the order it failed, and the order retries
public record InventoryUpdateFailed(Guid OrderId, string Reason) : IOrderMessage;

public record NotifyCustomer(Guid OrderId, string Text);

public record OrderStatus(Guid OrderId, string Stage, bool? Processed);

public class OrderActor : WorkflowActor
{
    public const decimal ApprovalThreshold = 50_000m;
    public static readonly TimeSpan ApprovalWindow = TimeSpan.FromDays(2);
    public const int StockUpdateAttempts = 3;

    private readonly Guid _id;
    private readonly IActorRef _store;

    private string _item = "";
    private int _quantity;
    private decimal _totalCost;
    private string _stage = "Received";
    private bool? _processed;
    private DateTimeOffset _approvalDueAt;
    private int _stockUpdateAttempts;

    public override string PersistenceId => $"order-{_id}";

    public OrderActor(Guid id, IActorRef store)
    {
        _id = id;
        _store = store;

        Step<PlaceOrder>((message, _) =>
        {
            _item = message.Item;
            _quantity = message.Quantity;
            _totalCost = message.TotalCost;
            return
            [
                tell(new NotifyCustomer(_id, $"Received order {_id} for {_quantity} {_item} at {_totalCost:C}")),
                tell(new ReserveInventory(_id, _item, _quantity))
            ];
        });

        Step<InventoryChecked>((result, at) =>
        {
            if (!result.Success) return finish(false, $"Insufficient inventory for {_item}");
            if (_totalCost <= ApprovalThreshold) return takePayment();

            _stage = "Waiting for approval";
            _approvalDueAt = at.Add(ApprovalWindow);
            return [tell(new RequestApproval(_id, _totalCost)), new StartTimer("approval", new ApprovalTimedOut(_id), ApprovalWindow)];
        });

        Step<ManagerDecision>((decision, _) =>
        {
            if (_stage != "Waiting for approval") return [];
            return decision.Approved ? takePayment() : finish(false, "Order was rejected by approver");
        });

        Step<ApprovalTimedOut>((_, _) => _stage == "Waiting for approval"
            ? finish(false, "Cancelling order because it didn't receive an approval")
            : []);

        Step<PaymentProcessed>((_, _) =>
        {
            _stage = "Updating inventory";
            _stockUpdateAttempts = 1;
            return [tell(new UpdateInventory(_id, _item, _quantity))];
        });

        Step<InventoryUpdated>((_, _) => finish(true, $"Order {_id} has completed!"));

        Step<InventoryUpdateFailed>((failed, _) =>
        {
            if (_stockUpdateAttempts++ < StockUpdateAttempts) return [tell(new UpdateInventory(_id, _item, _quantity))];
            return finish(false, $"Order {_id} Failed! Details: {failed.Reason}");
        });

        Command<GetState>(_ => Sender.Tell(new OrderStatus(_id, _stage, _processed)));

        // Back from a restart while waiting for the manager: the timer went with the old actor
        RecoveryDone(() =>
        {
            if (_stage == "Waiting for approval") Arm("approval", new ApprovalTimedOut(_id), _approvalDueAt);
        });
    }

    public static Props Props(Guid id, IActorRef store) => Akka.Actor.Props.Create(() => new OrderActor(id, store));

    private Outgoing tell(object message) => new(_store, message);

    private object[] takePayment()
    {
        _stage = "Processing payment";
        return [tell(new ProcessPayment(_id, _totalCost))];
    }

    private object[] finish(bool processed, string text)
    {
        _processed = processed;
        _stage = processed ? "Completed" : "Failed";
        Finished = true;
        return [tell(new NotifyCustomer(_id, text))];
    }
}

// The activities, as one actor
public class StorefrontActor : ReceiveActor
{
    public StorefrontActor(Storefront store)
    {
        Receive<ReserveInventory>(message => Sender.Tell(new InventoryChecked(message.OrderId, store.HasStock(message.Item, message.Quantity))));
        Receive<RequestApproval>(message => store.ApprovalRequests.Enqueue(message.OrderId));
        Receive<ProcessPayment>(message =>
        {
            store.Payments.Add(message.OrderId);
            Sender.Tell(new PaymentProcessed(message.OrderId));
        });
        Receive<UpdateInventory>(message =>
        {
            try
            {
                store.UpdateStock(message.Item, message.Quantity);
                Sender.Tell(new InventoryUpdated(message.OrderId));
            }
            catch (Exception ex)
            {
                Sender.Tell(new InventoryUpdateFailed(message.OrderId, ex.Message));
            }
        });
        Receive<NotifyCustomer>(message => store.Notifications.Enqueue((message.OrderId, message.Text)));
    }
}

public static class Orders
{
    public static IActorRef Start(ActorSystem system, Storefront store)
    {
        var storefront = system.ActorOf(Akka.Actor.Props.Create(() => new StorefrontActor(store)), "storefront");
        return WorkflowRegion.Start(system, "orders", id => OrderActor.Props(id, storefront),
            message => message switch
            {
                IOrderMessage x => x.OrderId,
                GetState x => x.Id,
                _ => null
            });
    }
}
