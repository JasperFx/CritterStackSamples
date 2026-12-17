using Akka.Actor;
using AkkaWorkflows.MoneyTransfer;

namespace AkkaWorkflows.Tests;

// The Wolverine sample's MoneyTransferTests, through Akka.NET's TestKit. The workflow's decisions live inside the actor's
// message handlers, so there's no host-free version of the Wolverine sample's pure-function test
public class MoneyTransferTests : WorkflowTestKit
{
    private readonly Bank _bank = new();
    private readonly IActorRef _transfers;

    public MoneyTransferTests() => _transfers = Transfers.Start(Sys, _bank);

    private (string from, string to) openAccounts(decimal fromBalance = 100m)
    {
        var from = $"from-{Guid.NewGuid():N}";
        var to = $"to-{Guid.NewGuid():N}";
        _bank.Open(from, fromBalance);
        _bank.Open(to, 0m);
        return (from, to);
    }

    [Fact]
    public async Task a_transfer_runs_every_step_and_completes()
    {
        var (from, to) = openAccounts();
        var id = Guid.NewGuid();
        var outcomes = Outcomes(typeof(TransferCompleted), typeof(TransferFailed));

        _transfers.Tell(new TransferMoney(id, from, to, 40m));

        outcomes.ExpectMsg<TransferCompleted>().TransferId.ShouldBe(id);
        _bank.BalanceOf(from).ShouldBe(60m);
        _bank.BalanceOf(to).ShouldBe(40m);
        (await StateOf<TransferStatus>(_transfers, id)).ShouldBe(new TransferStatus(id, true, false));
    }

    [Fact]
    public async Task a_failed_withdrawal_has_nothing_to_undo()
    {
        var (from, to) = openAccounts(fromBalance: 10m);
        var id = Guid.NewGuid();
        var outcomes = Outcomes(typeof(TransferCompleted), typeof(TransferFailed));

        _transfers.Tell(new TransferMoney(id, from, to, 40m));

        outcomes.ExpectMsg<TransferFailed>().Reason.ShouldContain("insufficient funds");

        // A terminal failure: one attempt, no retries, nothing to undo
        _bank.Calls.ShouldBe([$"withdraw {from}"]);
        (await StateOf<TransferStatus>(_transfers, id)).Compensated.ShouldBeTrue();
    }

    [Fact]
    public async Task a_failed_deposit_refunds_the_withdrawal()
    {
        var (from, to) = openAccounts();
        _bank.ClosedAccounts.Add(to);
        var outcomes = Outcomes(typeof(TransferFailed));

        _transfers.Tell(new TransferMoney(Guid.NewGuid(), from, to, 40m));

        outcomes.ExpectMsg<TransferFailed>();
        await Eventually(() => _bank.Calls.ShouldBe([$"withdraw {from}", $"deposit {to}", $"refund {from}"]));
        _bank.BalanceOf(from).ShouldBe(100m);
    }

    [Fact]
    public async Task a_last_step_that_keeps_failing_undoes_both_earlier_steps_newest_first()
    {
        var (from, to) = openAccounts();
        var id = Guid.NewGuid();
        _bank.LedgerRefuses.Add(id);
        var outcomes = Outcomes(typeof(TransferFailed));

        _transfers.Tell(new TransferMoney(id, from, to, 40m));

        outcomes.ExpectMsg<TransferFailed>();

        // Not terminal: three attempts in all, then the undo, newest first
        await Eventually(() => _bank.Calls.ShouldBe(
        [
            $"withdraw {from}", $"deposit {to}", $"record {id}", $"record {id}", $"record {id}", $"reverse {to}", $"refund {from}"
        ]));
        _bank.BalanceOf(from).ShouldBe(100m);
        _bank.BalanceOf(to).ShouldBe(0m);
    }
}
