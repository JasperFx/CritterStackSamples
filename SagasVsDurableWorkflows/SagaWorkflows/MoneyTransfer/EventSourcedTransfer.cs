using SagaWorkflows.MoneyTransfer.Fraud;
using Wolverine;

namespace SagaWorkflows.MoneyTransfer;

// The same money transfer as an event-sourced saga, on the same messages: run it with Workflows:Sagas set to
// EventSourced. Its state is its own event stream, and its undo stack is kept there too, as Wolverine's own events.

public record TransferStarted(Guid TransferId, string FromAccount, string ToAccount, decimal Amount);

public record FundsWithdrawn;

public record FundsDeposited;

public record TransferUndone(string Reason);

public class EventSourcedTransfer : EventSourcedSaga
{
    public Guid Id { get; set; }
    public string FromAccount { get; set; } = "";
    public string ToAccount { get; set; } = "";
    public decimal Amount { get; set; }

    public string? UndoneBecause { get; set; }

    public static (TransferStarted, OutgoingMessages) Start(TransferMoney command)
        => (new TransferStarted(command.TransferId, command.FromAccount, command.ToAccount, command.Amount),
            [new Withdraw(command.TransferId, command.FromAccount, command.Amount)]);

    public (FundsWithdrawn, OutgoingMessages) Handle(MoneyWithdrawn withdrawn)
    {
        PushUndo(new RefundWithdrawal(Id, FromAccount, Amount), "withdrawal");
        return (new FundsWithdrawn(),
            [Amount < Transfer.ScreeningThreshold ? deposit() : new ScreenTransfer(Id, FromAccount, Amount)]);
    }

    public OutgoingMessages Handle(TransferScreened screened) => [deposit()];

    public (FundsDeposited, OutgoingMessages) Handle(MoneyDeposited deposited)
    {
        PushUndo(new ReverseDeposit(Id, ToAccount, Amount), "deposit");
        return (new FundsDeposited(), [new RecordTransfer(Id, FromAccount, ToAccount, Amount)]);
    }

    public (SagaCompleted, OutgoingMessages) Handle(TransferRecorded recorded)
        => (new SagaCompleted(), [new TransferCompleted(Id)]);

    // The steps go out in OutgoingMessages, which no signature shows, so [Compensates] names them all
    [Compensates(typeof(Withdraw), typeof(Deposit), typeof(RecordTransfer), typeof(ScreenTransfer))]
    public (TransferUndone, OutgoingMessages) Compensate(ITransferStep failed, ExceptionInfo ex) => undo(ex.Message);

    public (TransferUndone, OutgoingMessages) Compensate(Deposit failed, ExceptionInfo ex)
        => undo($"The deposit to {failed.Account} was refused: {ex.Message}");

    private Deposit deposit() => new(Id, ToAccount, Amount);

    private (TransferUndone, OutgoingMessages) undo(string reason)
        => (new TransferUndone(reason), [..UndoMessages(), new TransferFailed(Id, reason)]);

    public void Apply(TransferStarted e)
    {
        Id = e.TransferId;
        FromAccount = e.FromAccount;
        ToAccount = e.ToAccount;
        Amount = e.Amount;
    }

    // Kept as business facts; the undo stack, not these, decides what a failure undoes
    public void Apply(FundsWithdrawn e) { }

    public void Apply(FundsDeposited e) { }

    public void Apply(TransferUndone e) => UndoneBecause = e.Reason;
}
