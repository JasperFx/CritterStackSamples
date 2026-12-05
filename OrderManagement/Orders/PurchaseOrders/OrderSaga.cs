using Messages;
using Orders.Credit;
using Wolverine;

namespace Orders.PurchaseOrders;

// Runs from OrderPlaced to a decision: reserve the customer's credit, then approve or reject the order.
// The saga is named Order, so every message that carries an OrderId finds it without any attribute
public class Order : Saga
{
    public string? Id { get; set; }
    public string CustomerId { get; set; } = "";
    public decimal Amount { get; set; }

    // OrderPlaced arrives from the order-management.orders-placed exchange
    public static (Order, ReserveCredit) Start(OrderPlaced placed)
        => (new Order { Id = placed.OrderId, CustomerId = placed.CustomerId, Amount = placed.Amount },
            new ReserveCredit(placed.OrderId, placed.CustomerId, placed.Amount));

    public ApproveOrder Handle(CreditReserved reserved)
    {
        MarkCompleted();
        return new ApproveOrder(Id!);
    }

    public RejectOrder Handle(CreditLimitExceeded exceeded)
    {
        MarkCompleted();
        return new RejectOrder(Id!, exceeded.Reason);
    }
}
