using Wolverine.Http;
using Wolverine.Persistence;

namespace AppWithMiddleware;

public record OpenAccount(decimal Balance, decimal MinimumThreshold);

// Enough HTTP to try the sample out with curl. Debits and credits are
// posted to /accounts/debit and /accounts/credit, mapped in Program.cs
public static class AccountEndpoints
{
    [WolverinePost("/accounts")]
    public static (CreationResponse<Guid>, Insert<Account>) Post(OpenAccount command)
    {
        var account = new Account
        {
            Id = Guid.CreateVersion7(),
            Balance = command.Balance,
            MinimumThreshold = command.MinimumThreshold
        };

        return (new CreationResponse<Guid>($"/accounts/{account.Id}", account.Id), Storage.Insert(account));
    }

    // [Entity] loads the account by the id in the route, and answers 404 if there isn't one
    [WolverineGet("/accounts/{id}")]
    public static Account Get([Entity] Account account) => account;
}
