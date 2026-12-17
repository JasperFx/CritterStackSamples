using NServiceBus.Testing;
using NServiceBusWorkflows.MoneyTransfer;

namespace NServiceBusWorkflows.Tests;

// The Wolverine sample's MoneyTransferTests. The bank's replies are simulated from the same in-memory bank, so the
// balances move; the undo commands are only sent, since no handler runs here, so the tests check what the saga sent
public class MoneyTransferTests
{
    private readonly Bank _bank = new();
    private readonly List<TestableSaga<TransferSaga, TransferData>.HandleResult> _results = [];

    private TestableSaga<TransferSaga, TransferData> newSaga() => new(() => new TransferSaga());

    // SimulateReply takes one reply type per command, and a bank step replies either its success or StepRefused, so
    // the tests play the bank's part by hand: answer each command the saga sends until nothing is left
    private async Task run(TestableSaga<TransferSaga, TransferData> saga, TransferMoney message, bool ledgerReplies = true)
    {
        var result = await saga.Handle(message);
        var pending = new Queue<TestableSaga<TransferSaga, TransferData>.HandleResult>([result]);
        while (pending.TryDequeue(out var handled))
        {
            _results.Add(handled);
            foreach (var sent in handled.Context.SentMessages.Select(x => x.Message))
            {
                var next = sent switch
                {
                    Withdraw x => await reply(saga, result.SagaId, () => _bank.Withdraw(x.Account, x.Amount), new MoneyWithdrawn(x.TransferId), x.TransferId),
                    Deposit x => await reply(saga, result.SagaId, () => _bank.Deposit(x.Account, x.Amount), new MoneyDeposited(x.TransferId), x.TransferId),
                    RecordTransfer x when ledgerReplies => await saga.HandleReply(result.SagaId, new TransferRecorded(x.TransferId)),
                    _ => null
                };
                if (next is not null) pending.Enqueue(next);
            }
        }
    }

    // What BankHandler replies, without the handler
    private static async Task<TestableSaga<TransferSaga, TransferData>.HandleResult> reply<T>(
        TestableSaga<TransferSaga, TransferData> saga, Guid sagaId, Action step, T success, Guid transferId)
    {
        try
        {
            step();
        }
        catch (Exception ex) when (Bank.IsTerminal(ex))
        {
            return await saga.HandleReply(sagaId, new StepRefused(transferId, ex.Message));
        }

        return await saga.HandleReply(sagaId, success);
    }

    private object[] sent() => _results.SelectMany(x => x.Context.SentMessages).Select(x => x.Message).ToArray();
    private object[] published() => _results.SelectMany(x => x.Context.PublishedMessages).Select(x => x.Message).ToArray();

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

        await run(newSaga(), new TransferMoney(id, from, to, 40m));

        published().OfType<TransferCompleted>().Single().TransferId.ShouldBe(id);
        _results.Last().Completed.ShouldBeTrue();
        _bank.BalanceOf(from).ShouldBe(60m);
        _bank.BalanceOf(to).ShouldBe(40m);
    }

    [Fact]
    public async Task a_failed_withdrawal_has_nothing_to_undo()
    {
        var (from, to) = openAccounts(fromBalance: 10m);

        await run(newSaga(), new TransferMoney(Guid.NewGuid(), from, to, 40m));

        published().OfType<TransferFailed>().Single().Reason.ShouldContain("insufficient funds");
        sent().OfType<RefundWithdrawal>().ShouldBeEmpty();
        sent().OfType<ReverseDeposit>().ShouldBeEmpty();
        _bank.BalanceOf(from).ShouldBe(10m);
    }

    [Fact]
    public async Task a_failed_deposit_refunds_the_withdrawal()
    {
        var (from, to) = openAccounts();
        _bank.ClosedAccounts.Add(to);

        await run(newSaga(), new TransferMoney(Guid.NewGuid(), from, to, 40m));

        sent().OfType<RefundWithdrawal>().Single().Account.ShouldBe(from);
        sent().OfType<ReverseDeposit>().ShouldBeEmpty();
    }

    // The Wolverine test also checks the ledger was tried three times. Retries are endpoint configuration here, and
    // TestableSaga doesn't run them; the saga only learns of the failure when its watchdog fires
    [Fact]
    public async Task a_last_step_that_never_completes_undoes_both_earlier_steps_newest_first()
    {
        var (from, to) = openAccounts();
        var saga = newSaga();

        await run(saga, new TransferMoney(Guid.NewGuid(), from, to, 40m), ledgerReplies: false);
        _results.AddRange(await saga.AdvanceTime(TransferSaga.RecordingWindow));

        sent().Where(x => x is ReverseDeposit or RefundWithdrawal).Select(x => x.GetType())
            .ShouldBe([typeof(ReverseDeposit), typeof(RefundWithdrawal)]);
        published().OfType<TransferFailed>().ShouldHaveSingleItem();
    }

    [Fact]
    public async Task undo_only_covers_the_steps_that_happened()
    {
        var saga = newSaga();
        var id = Guid.NewGuid();

        var started = await saga.Handle(new TransferMoney(id, "a", "b", 5m));
        await saga.HandleReply(started.SagaId, new MoneyWithdrawn(id));
        var refused = await saga.HandleReply(started.SagaId, new StepRefused(id, "closed"));

        refused.Context.SentMessages.Select(x => x.Message.GetType()).ShouldBe([typeof(RefundWithdrawal)]);
    }
}

public class BankHandlerTests
{
    [Fact]
    public async Task a_refusal_is_a_reply_not_an_exception()
    {
        var bank = new Bank();
        bank.Open("a", 10m);
        var context = new TestableMessageHandlerContext();
        var id = Guid.NewGuid();

        await new BankHandler(bank).Handle(new Withdraw(id, "a", 40m), context);

        context.RepliedMessages.Single().Message.ShouldBeOfType<StepRefused>().TransferId.ShouldBe(id);
    }

    [Fact]
    public async Task a_ledger_outage_throws_so_it_is_retried()
    {
        var bank = new Bank();
        var id = Guid.NewGuid();
        bank.LedgerRefuses.Add(id);

        await Should.ThrowAsync<LedgerUnavailableException>(() =>
            new BankHandler(bank).Handle(new RecordTransfer(id), new TestableMessageHandlerContext()));
    }
}
