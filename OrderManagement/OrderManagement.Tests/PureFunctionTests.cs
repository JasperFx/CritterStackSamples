using Messages;
using Orders.Credit;
using Orders.PurchaseOrders;
using Wolverine.Persistence;

namespace OrderManagement.Tests;

// The saga and the credit check are pure functions: no host, no broker, no database
public class PureFunctionTests
{
    [Fact]
    public void an_order_starts_by_reserving_credit()
    {
        var (order, reserve) = Order.Start(new OrderPlaced("o1", "jane", 100m));

        order.Id.ShouldBe("o1");
        reserve.ShouldBe(new ReserveCredit("o1", "jane", 100m));
    }

    [Fact]
    public void reserved_credit_approves_the_order_and_ends_the_saga()
    {
        var order = new Order { Id = "o1" };

        order.Handle(new CreditReserved("o1", "jane")).ShouldBe(new ApproveOrder("o1"));
        order.IsCompleted().ShouldBeTrue();
    }

    [Fact]
    public void reserving_credit_within_the_limit()
    {
        var credit = new CustomerCredit { Id = "jane", Limit = 1_000m, Reserved = 200m };

        var (messages, storage) = ReserveCreditHandler.Handle(new ReserveCredit("o1", "jane", 800m), credit);

        messages.Single().ShouldBe(new CreditReserved("o1", "jane"));
        storage.ShouldBeOfType<Update<CustomerCredit>>();
        credit.Available.ShouldBe(0m);
    }

    [Fact]
    public void reserving_more_than_is_left()
    {
        var credit = new CustomerCredit { Id = "jane", Limit = 1_000m, Reserved = 200m };

        var (messages, storage) = ReserveCreditHandler.Handle(new ReserveCredit("o1", "jane", 900m), credit);

        messages.Single().ShouldBeOfType<CreditLimitExceeded>().Reason.ShouldBe("Only 800 of 1000 credit left");
        storage.ShouldBeOfType<Nothing<CustomerCredit>>();
    }
}
