using MassTransit;
using MassTransitWorkflows.MoneyTransfer;

namespace MassTransitWorkflows.Tests;

// The Wolverine sample's MoneyTransferTests, through the MassTransit test harness. There is no host-free version of
// the Wolverine sample's pure-function test: a state machine only runs inside a bus
public class MoneyTransferTests : HarnessContext
{
    private (string from, string to) openAccounts(decimal fromBalance = 100m)
    {
        var from = $"from-{Guid.NewGuid():N}";
        var to = $"to-{Guid.NewGuid():N}";
        Bank.Open(from, fromBalance);
        Bank.Open(to, 0m);
        return (from, to);
    }

    private async Task<TransferState> compensated(Guid id)
    {
        var transfers = Saga<TransferStateMachine, TransferState>();
        (await transfers.Exists(id, x => x.Compensated)).ShouldNotBeNull();
        return transfers.Sagas.Contains(id)!;
    }

    // The undo messages are published by the saga in order; their consumers may run in any order
    private object[] undoPublished(Guid id)
        => Harness.Published.Select(x => x.MessageObject is ReverseDeposit d && d.TransferId == id
                || x.MessageObject is RefundWithdrawal r && r.TransferId == id)
            .Select(x => x.MessageObject).ToArray();

    [Fact]
    public async Task a_transfer_runs_every_step_and_completes()
    {
        var (from, to) = openAccounts();
        var id = Guid.NewGuid();

        await Harness.Bus.Publish(new TransferMoney(id, from, to, 40m));

        (await Harness.Published.Any<TransferCompleted>(x => x.Context.Message.TransferId == id)).ShouldBeTrue();
        (await Saga<TransferStateMachine, TransferState>().NotExists(id)).ShouldBeNull();
        Bank.BalanceOf(from).ShouldBe(60m);
        Bank.BalanceOf(to).ShouldBe(40m);
    }

    [Fact]
    public async Task a_failed_withdrawal_has_nothing_to_undo()
    {
        var (from, to) = openAccounts(fromBalance: 10m);
        var id = Guid.NewGuid();

        await Harness.Bus.Publish(new TransferMoney(id, from, to, 40m));

        (await compensated(id)).FailureReason.ShouldContain("insufficient funds");

        // A terminal failure: one attempt, no retries
        Bank.Calls.Count(x => x == $"withdraw {from}").ShouldBe(1);
        undoPublished(id).ShouldBeEmpty();
        Bank.BalanceOf(from).ShouldBe(10m);
    }

    [Fact]
    public async Task a_failed_deposit_refunds_the_withdrawal()
    {
        var (from, to) = openAccounts();
        Bank.ClosedAccounts.Add(to);
        var id = Guid.NewGuid();

        await Harness.Bus.Publish(new TransferMoney(id, from, to, 40m));

        await compensated(id);
        (await Harness.Consumed.Any<RefundWithdrawal>(x => x.Context.Message.TransferId == id)).ShouldBeTrue();
        undoPublished(id).ShouldHaveSingleItem().ShouldBeOfType<RefundWithdrawal>();
        Bank.BalanceOf(from).ShouldBe(100m);
    }

    [Fact]
    public async Task a_last_step_that_keeps_failing_undoes_both_earlier_steps_newest_first()
    {
        var (from, to) = openAccounts();
        var id = Guid.NewGuid();
        Bank.LedgerRefuses.Add(id);

        await Harness.Bus.Publish(new TransferMoney(id, from, to, 40m));

        await compensated(id);

        // Not terminal: three attempts in all, then the Fault<RecordTransfer> comes back to the saga
        Bank.Calls.Count(x => x == $"record {id}").ShouldBe(3);
        undoPublished(id).Select(x => x.GetType()).ShouldBe([typeof(ReverseDeposit), typeof(RefundWithdrawal)]);

        (await Harness.Consumed.Any<RefundWithdrawal>(x => x.Context.Message.TransferId == id)).ShouldBeTrue();
        (await Harness.Consumed.Any<ReverseDeposit>(x => x.Context.Message.TransferId == id)).ShouldBeTrue();
        Bank.BalanceOf(from).ShouldBe(100m);
        Bank.BalanceOf(to).ShouldBe(0m);
    }
}
