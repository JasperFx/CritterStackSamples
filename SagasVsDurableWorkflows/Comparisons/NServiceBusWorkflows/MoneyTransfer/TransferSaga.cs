namespace NServiceBusWorkflows.MoneyTransfer;

// The Wolverine sample's MoneyTransfer/Transfer.cs as an NServiceBus saga: withdraw, deposit, record; when a step fails
// for good, undo what already happened, newest first. The fraud screening step of the Wolverine version is left out of
// every port.

public record TransferMoney(Guid TransferId, string FromAccount, string ToAccount, decimal Amount) : ICommand;

public record Withdraw(Guid TransferId, string Account, decimal Amount) : ICommand;
public record Deposit(Guid TransferId, string Account, decimal Amount) : ICommand;
public record RecordTransfer(Guid TransferId) : ICommand;

public record MoneyWithdrawn(Guid TransferId) : IMessage;
public record MoneyDeposited(Guid TransferId) : IMessage;
public record TransferRecorded(Guid TransferId) : IMessage;

// A failed handler is invisible to the saga in NServiceBus, so a step the bank refuses (a business failure, not worth
// retrying) comes back as a reply
public record StepRefused(Guid TransferId, string Reason) : IMessage;

public record RefundWithdrawal(Guid TransferId, string Account, decimal Amount) : ICommand;
public record ReverseDeposit(Guid TransferId, string Account, decimal Amount) : ICommand;

public record TransferCompleted(Guid TransferId) : IEvent;
public record TransferFailed(Guid TransferId, string Reason) : IEvent;

// A step that is worth retrying, the ledger, goes to the error queue when its retries run out, and the saga only notices
// because this watchdog fires
public class RecordingOverdue;

public class TransferData : ContainSagaData
{
    public Guid TransferId { get; set; }
    public string FromAccount { get; set; } = "";
    public string ToAccount { get; set; } = "";
    public decimal Amount { get; set; }

    // The compensation stack, as flags
    public bool Withdrawn { get; set; }
    public bool Deposited { get; set; }
    public bool Recorded { get; set; }
}

public class TransferSaga : Saga<TransferData>,
    IAmStartedByMessages<TransferMoney>,
    IHandleMessages<MoneyWithdrawn>,
    IHandleMessages<MoneyDeposited>,
    IHandleMessages<TransferRecorded>,
    IHandleMessages<StepRefused>,
    IHandleTimeouts<RecordingOverdue>
{
    // How long recording may take, its retries included
    public static readonly TimeSpan RecordingWindow = TimeSpan.FromMinutes(5);

    protected override void ConfigureHowToFindSaga(SagaPropertyMapper<TransferData> mapper)
        => mapper.MapSaga(saga => saga.TransferId).ToMessage<TransferMoney>(message => message.TransferId);

    public Task Handle(TransferMoney message, IMessageHandlerContext context)
    {
        Data.FromAccount = message.FromAccount;
        Data.ToAccount = message.ToAccount;
        Data.Amount = message.Amount;
        return context.Send(new Withdraw(Data.TransferId, Data.FromAccount, Data.Amount));
    }

    public Task Handle(MoneyWithdrawn message, IMessageHandlerContext context)
    {
        Data.Withdrawn = true;
        return context.Send(new Deposit(Data.TransferId, Data.ToAccount, Data.Amount));
    }

    public async Task Handle(MoneyDeposited message, IMessageHandlerContext context)
    {
        Data.Deposited = true;
        await context.Send(new RecordTransfer(Data.TransferId));
        await RequestTimeout<RecordingOverdue>(context, RecordingWindow);
    }

    public async Task Handle(TransferRecorded message, IMessageHandlerContext context)
    {
        Data.Recorded = true;
        await context.Publish(new TransferCompleted(Data.TransferId));
        MarkAsComplete();
    }

    public Task Handle(StepRefused message, IMessageHandlerContext context) => compensate(context, message.Reason);

    public Task Timeout(RecordingOverdue state, IMessageHandlerContext context)
        => Data.Recorded ? Task.CompletedTask : compensate(context, "The transfer could not be recorded in time");

    // Undo what happened, newest first
    private async Task compensate(IMessageHandlerContext context, string reason)
    {
        if (Data.Deposited) await context.Send(new ReverseDeposit(Data.TransferId, Data.ToAccount, Data.Amount));
        if (Data.Withdrawn) await context.Send(new RefundWithdrawal(Data.TransferId, Data.FromAccount, Data.Amount));

        await context.Publish(new TransferFailed(Data.TransferId, reason));
        MarkAsComplete();
    }
}
