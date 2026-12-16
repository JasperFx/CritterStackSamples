namespace NServiceBusWorkflows.MoneyTransfer;

// The activities. A refusal is caught here and replied, because the saga can't see an exception; the ledger outage is
// left to throw, so recoverability retries it
public class BankHandler(Bank bank) :
    IHandleMessages<Withdraw>,
    IHandleMessages<Deposit>,
    IHandleMessages<RecordTransfer>,
    IHandleMessages<RefundWithdrawal>,
    IHandleMessages<ReverseDeposit>
{
    public Task Handle(Withdraw message, IMessageHandlerContext context)
        => attempt(context, message.TransferId, () => bank.Withdraw(message.Account, message.Amount),
            new MoneyWithdrawn(message.TransferId));

    public Task Handle(Deposit message, IMessageHandlerContext context)
        => attempt(context, message.TransferId, () => bank.Deposit(message.Account, message.Amount),
            new MoneyDeposited(message.TransferId));

    public Task Handle(RecordTransfer message, IMessageHandlerContext context)
    {
        bank.Record(message.TransferId);
        return context.Reply(new TransferRecorded(message.TransferId));
    }

    public Task Handle(RefundWithdrawal message, IMessageHandlerContext context)
    {
        bank.Refund(message.Account, message.Amount);
        return Task.CompletedTask;
    }

    public Task Handle(ReverseDeposit message, IMessageHandlerContext context)
    {
        bank.Reverse(message.Account, message.Amount);
        return Task.CompletedTask;
    }

    private static Task attempt(IMessageHandlerContext context, Guid transferId, Action step, object success)
    {
        try
        {
            step();
        }
        catch (Exception ex) when (Bank.IsTerminal(ex))
        {
            return context.Reply(new StepRefused(transferId, ex.Message));
        }

        return context.Reply(success);
    }
}
