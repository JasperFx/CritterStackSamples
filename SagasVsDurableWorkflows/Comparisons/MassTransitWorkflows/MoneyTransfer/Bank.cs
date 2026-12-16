using System.Collections.Concurrent;

namespace MassTransitWorkflows.MoneyTransfer;

// The same bank as the Wolverine sample's, without its fraud screening step

/// <summary>Not worth retrying: the transfer is refused and compensated at once</summary>
public class InsufficientFundsException(string account) : Exception($"Account {account} has insufficient funds");

/// <summary>Not worth retrying</summary>
public class AccountClosedException(string account) : Exception($"Account {account} is closed");

/// <summary>Worth retrying, then compensated</summary>
public class LedgerUnavailableException() : Exception("The ledger is unavailable");

/// <summary>A stand-in for the bank's systems, in memory</summary>
public class Bank
{
    private readonly ConcurrentDictionary<string, decimal> _balances = new();

    public ConcurrentBag<string> ClosedAccounts { get; } = [];
    public ConcurrentBag<Guid> LedgerRefuses { get; } = [];
    public ConcurrentQueue<string> Calls { get; } = new();

    public void Open(string account, decimal balance) => _balances[account] = balance;

    public decimal BalanceOf(string account) => _balances.GetValueOrDefault(account);

    public void Withdraw(string account, decimal amount)
    {
        Calls.Enqueue($"withdraw {account}");
        if (BalanceOf(account) < amount) throw new InsufficientFundsException(account);
        _balances.AddOrUpdate(account, -amount, (_, balance) => balance - amount);
    }

    public void Deposit(string account, decimal amount)
    {
        Calls.Enqueue($"deposit {account}");
        if (ClosedAccounts.Contains(account)) throw new AccountClosedException(account);
        _balances.AddOrUpdate(account, amount, (_, balance) => balance + amount);
    }

    public void Record(Guid transferId)
    {
        Calls.Enqueue($"record {transferId}");
        if (LedgerRefuses.Contains(transferId)) throw new LedgerUnavailableException();
    }

    public void Refund(string account, decimal amount)
    {
        Calls.Enqueue($"refund {account}");
        _balances.AddOrUpdate(account, amount, (_, balance) => balance + amount);
    }

    public void Reverse(string account, decimal amount)
    {
        Calls.Enqueue($"reverse {account}");
        _balances.AddOrUpdate(account, -amount, (_, balance) => balance - amount);
    }

    public static bool IsTerminal(Exception ex) => ex is InsufficientFundsException or AccountClosedException;
}
