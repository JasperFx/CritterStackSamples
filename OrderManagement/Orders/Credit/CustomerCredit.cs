using Marten;
using Marten.Schema;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence;

namespace Orders.Credit;

// How much a customer may have on order, and how much of it is taken
[UseOptimisticConcurrency]
public class CustomerCredit
{
    // The customer's email address
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal Limit { get; set; }
    public decimal Reserved { get; set; }

    public decimal Available => Limit - Reserved;
}

public record ReserveCredit(string OrderId, string CustomerId, decimal Amount);

public record CreditReserved(string OrderId, string CustomerId);

public record CreditLimitExceeded(string OrderId, string CustomerId, string Reason);

public static class ReserveCreditHandler
{
    public static (OutgoingMessages, IStorageAction<CustomerCredit>) Handle(
        ReserveCredit command,

        // Load the customer's credit by the command's CustomerId. Required = false: an unknown customer
        // is a rejected order, not a message that can't be handled
        [Entity(nameof(ReserveCredit.CustomerId), Required = false)] CustomerCredit? credit)
    {
        if (credit is null)
        {
            return ([new CreditLimitExceeded(command.OrderId, command.CustomerId, "Unknown customer")],
                Storage.Nothing<CustomerCredit>());
        }

        if (credit.Available < command.Amount)
        {
            return ([new CreditLimitExceeded(command.OrderId, command.CustomerId,
                    $"Only {credit.Available} of {credit.Limit} credit left")],
                Storage.Nothing<CustomerCredit>());
        }

        credit.Reserved += command.Amount;
        return ([new CreditReserved(command.OrderId, command.CustomerId)], Storage.Update(credit));
    }
}

public static class CustomerCreditEndpoints
{
    [WolverineGet("/customers")]
    public static IReadOnlyList<CustomerCredit> Get([All] IReadOnlyList<CustomerCredit> customers) => customers;
}

// The customers the original sample's retail client picked from, each with a credit limit
public class CustomerSeed : IInitialData
{
    public static readonly CustomerCredit[] Customers =
    [
        new() { Id = "janedoe@tempuri.org", Name = "Jane Doe", Limit = 25_000m },
        new() { Id = "johndoe@tempuri.org", Name = "John Doe", Limit = 10_000m },
        new() { Id = "alice@tempuri.org", Name = "Alice Doe", Limit = 5_000m },
        new() { Id = "bob@tempuri.org", Name = "Bob Doe", Limit = 1_000m }
    ];

    public async Task Populate(IDocumentStore store, CancellationToken cancellation)
    {
        await using var session = store.LightweightSession();

        // Only the first time: a restart mustn't wipe out the credit already reserved
        if (await session.Query<CustomerCredit>().AnyAsync(cancellation)) return;

        session.Store(Customers);
        await session.SaveChangesAsync(cancellation);
    }
}
