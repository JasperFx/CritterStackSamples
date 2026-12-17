namespace MassTransitWorkflows.MoneyTransfer;

// The Wolverine sample's MoneyTransfer/Transfer.cs as a MassTransit state machine saga: withdraw, deposit, record; when
// a step fails for good, undo what already happened, newest first.

public record TransferMoney(Guid TransferId, string FromAccount, string ToAccount, decimal Amount);

public record Withdraw(Guid TransferId, string Account, decimal Amount);
public record Deposit(Guid TransferId, string Account, decimal Amount);
public record RecordTransfer(Guid TransferId);

public record MoneyWithdrawn(Guid TransferId);
public record MoneyDeposited(Guid TransferId);
public record TransferRecorded(Guid TransferId);

public record RefundWithdrawal(Guid TransferId, string Account, decimal Amount);
public record ReverseDeposit(Guid TransferId, string Account, decimal Amount);

public record TransferCompleted(Guid TransferId);
public record TransferFailed(Guid TransferId, string Reason);

public class TransferState : SagaStateMachineInstance
{
    public Guid CorrelationId { get; set; }
    public string CurrentState { get; set; } = "";
    public string FromAccount { get; set; } = "";
    public string ToAccount { get; set; } = "";
    public decimal Amount { get; set; }

    // The compensation stack, as flags
    public bool Withdrawn { get; set; }
    public bool Deposited { get; set; }
    public string? FailureReason { get; set; }
}

public class TransferStateMachine : MassTransitStateMachine<TransferState>
{
    public State Withdrawing { get; private set; } = null!;
    public State Depositing { get; private set; } = null!;
    public State Recording { get; private set; } = null!;
    public State Compensated { get; private set; } = null!;

    public Event<TransferMoney> Started { get; private set; } = null!;
    public Event<MoneyWithdrawn> Withdrawn { get; private set; } = null!;
    public Event<MoneyDeposited> Deposited { get; private set; } = null!;
    public Event<TransferRecorded> Recorded { get; private set; } = null!;

    // Each step's Fault<T>, published when it fails for good. Fault<T> isn't covariant, so one event per step
    public Event<Fault<Withdraw>> WithdrawFailed { get; private set; } = null!;
    public Event<Fault<Deposit>> DepositFailed { get; private set; } = null!;
    public Event<Fault<RecordTransfer>> RecordFailed { get; private set; } = null!;

    public TransferStateMachine()
    {
        InstanceState(x => x.CurrentState);

        Event(() => Started, x => x.CorrelateById(context => context.Message.TransferId));
        Event(() => Withdrawn, x => x.CorrelateById(context => context.Message.TransferId));
        Event(() => Deposited, x => x.CorrelateById(context => context.Message.TransferId));
        Event(() => Recorded, x => x.CorrelateById(context => context.Message.TransferId));
        Event(() => WithdrawFailed, x => x.CorrelateById(context => context.Message.Message.TransferId));
        Event(() => DepositFailed, x => x.CorrelateById(context => context.Message.Message.TransferId));
        Event(() => RecordFailed, x => x.CorrelateById(context => context.Message.Message.TransferId));

        Initially(
            When(Started)
                .Then(context =>
                {
                    context.Saga.FromAccount = context.Message.FromAccount;
                    context.Saga.ToAccount = context.Message.ToAccount;
                    context.Saga.Amount = context.Message.Amount;
                })
                .Publish(context => new Withdraw(context.Saga.CorrelationId, context.Saga.FromAccount, context.Saga.Amount))
                .TransitionTo(Withdrawing));

        During(Withdrawing,
            When(Withdrawn)
                .Then(context => context.Saga.Withdrawn = true)
                .Publish(context => new Deposit(context.Saga.CorrelationId, context.Saga.ToAccount, context.Saga.Amount))
                .TransitionTo(Depositing),
            When(WithdrawFailed).Then(context => context.Saga.FailureReason = context.Message.Exceptions[0].Message)
                .Compensate(Compensated));

        During(Depositing,
            When(Deposited)
                .Then(context => context.Saga.Deposited = true)
                .Publish(context => new RecordTransfer(context.Saga.CorrelationId))
                .TransitionTo(Recording),
            When(DepositFailed).Then(context => context.Saga.FailureReason = context.Message.Exceptions[0].Message)
                .Compensate(Compensated));

        During(Recording,
            When(Recorded)
                .Publish(context => new TransferCompleted(context.Saga.CorrelationId))
                .Finalize(),
            When(RecordFailed).Then(context => context.Saga.FailureReason = context.Message.Exceptions[0].Message)
                .Compensate(Compensated));

        // A completed transfer is deleted; a compensated one is kept, as Wolverine's CompensatingSaga keeps it
        SetCompletedWhenFinalized();
    }
}

public static class TransferCompensation
{
    // Undo what happened, newest first. Shared by the three failure events through a generic extension method
    public static EventActivityBinder<TransferState, T> Compensate<T>(this EventActivityBinder<TransferState, T> binder,
        State compensated) where T : class
        => binder
            .If(context => context.Saga.Deposited, then => then.Publish(context =>
                new ReverseDeposit(context.Saga.CorrelationId, context.Saga.ToAccount, context.Saga.Amount)))
            .If(context => context.Saga.Withdrawn, then => then.Publish(context =>
                new RefundWithdrawal(context.Saga.CorrelationId, context.Saga.FromAccount, context.Saga.Amount)))
            .Publish(context => new TransferFailed(context.Saga.CorrelationId, context.Saga.FailureReason!))
            .TransitionTo(compensated);
}

// The activities. An exception is the failure: retried unless it's a terminal one, then a Fault<T> goes to the saga
public class BankConsumer(Bank bank) :
    IConsumer<Withdraw>,
    IConsumer<Deposit>,
    IConsumer<RecordTransfer>,
    IConsumer<RefundWithdrawal>,
    IConsumer<ReverseDeposit>
{
    public Task Consume(ConsumeContext<Withdraw> context)
    {
        bank.Withdraw(context.Message.Account, context.Message.Amount);
        return context.Publish(new MoneyWithdrawn(context.Message.TransferId));
    }

    public Task Consume(ConsumeContext<Deposit> context)
    {
        bank.Deposit(context.Message.Account, context.Message.Amount);
        return context.Publish(new MoneyDeposited(context.Message.TransferId));
    }

    public Task Consume(ConsumeContext<RecordTransfer> context)
    {
        bank.Record(context.Message.TransferId);
        return context.Publish(new TransferRecorded(context.Message.TransferId));
    }

    public Task Consume(ConsumeContext<RefundWithdrawal> context)
    {
        bank.Refund(context.Message.Account, context.Message.Amount);
        return Task.CompletedTask;
    }

    public Task Consume(ConsumeContext<ReverseDeposit> context)
    {
        bank.Reverse(context.Message.Account, context.Message.Amount);
        return Task.CompletedTask;
    }
}
