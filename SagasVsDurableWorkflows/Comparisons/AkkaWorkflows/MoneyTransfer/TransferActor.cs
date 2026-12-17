using Akka.Actor;

namespace AkkaWorkflows.MoneyTransfer;

// The Wolverine sample's MoneyTransfer/Transfer.cs as an Akka.NET persistent actor: withdraw, deposit, record; when a
// step fails for good, undo what already happened, newest first.

public interface ITransferMessage
{
    Guid TransferId { get; }
}

public record TransferMoney(Guid TransferId, string FromAccount, string ToAccount, decimal Amount) : ITransferMessage;

public record Withdraw(Guid TransferId, string Account, decimal Amount);
public record Deposit(Guid TransferId, string Account, decimal Amount);
public record RecordTransfer(Guid TransferId);

public record StepSucceeded(Guid TransferId, object Step) : ITransferMessage;

// The bank tells the transfer that a step failed, and whether it's worth trying again; the transfer does the retrying
public record StepFailed(Guid TransferId, object Step, string Reason, bool Terminal) : ITransferMessage;

public record RefundWithdrawal(Guid TransferId, string Account, decimal Amount);
public record ReverseDeposit(Guid TransferId, string Account, decimal Amount);

public record TransferCompleted(Guid TransferId);
public record TransferFailed(Guid TransferId, string Reason);

public record TransferStatus(Guid TransferId, bool Finished, bool Compensated);

public class TransferActor : WorkflowActor
{
    public const int Attempts = 3;

    private readonly Guid _id;
    private readonly IActorRef _bank;

    private string _from = "";
    private string _to = "";
    private decimal _amount;
    private int _attempt;
    private bool _compensated;

    // The compensation stack, newest on top
    private readonly Stack<object> _undo = new();

    public override string PersistenceId => $"transfer-{_id}";

    public TransferActor(Guid id, IActorRef bank)
    {
        _id = id;
        _bank = bank;

        Step<TransferMoney>((message, _) =>
        {
            _from = message.FromAccount;
            _to = message.ToAccount;
            _amount = message.Amount;
            return next(new Withdraw(_id, _from, _amount));
        });

        Step<StepSucceeded>((succeeded, _) =>
        {
            switch (succeeded.Step)
            {
                case Withdraw:
                    _undo.Push(new RefundWithdrawal(_id, _from, _amount));
                    return next(new Deposit(_id, _to, _amount));
                case Deposit:
                    _undo.Push(new ReverseDeposit(_id, _to, _amount));
                    return next(new RecordTransfer(_id));
                default:
                    Finished = true;
                    return [new Publish(new TransferCompleted(_id))];
            }
        });

        Step<StepFailed>((failed, _) =>
        {
            if (!failed.Terminal && _attempt++ < Attempts) return [new Outgoing(_bank, failed.Step)];

            Finished = true;
            _compensated = true;
            return [.._undo.Select(undo => new Outgoing(_bank, undo)), new Publish(new TransferFailed(_id, failed.Reason))];
        });

        Command<GetState>(_ => Sender.Tell(new TransferStatus(_id, Finished, _compensated)));
    }

    public static Props Props(Guid id, IActorRef bank) => Akka.Actor.Props.Create(() => new TransferActor(id, bank));

    private object[] next(object step)
    {
        _attempt = 1;
        return [new Outgoing(_bank, step)];
    }
}

// The activities. Every step replies, success or failure
public class BankActor : ReceiveActor
{
    public BankActor(Bank bank)
    {
        Receive<Withdraw>(step => attempt(step, step.TransferId, () => bank.Withdraw(step.Account, step.Amount)));
        Receive<Deposit>(step => attempt(step, step.TransferId, () => bank.Deposit(step.Account, step.Amount)));
        Receive<RecordTransfer>(step => attempt(step, step.TransferId, () => bank.Record(step.TransferId)));
        Receive<RefundWithdrawal>(undo => bank.Refund(undo.Account, undo.Amount));
        Receive<ReverseDeposit>(undo => bank.Reverse(undo.Account, undo.Amount));
    }

    private void attempt(object step, Guid transferId, Action action)
    {
        try
        {
            action();
            Sender.Tell(new StepSucceeded(transferId, step));
        }
        catch (Exception ex)
        {
            Sender.Tell(new StepFailed(transferId, step, ex.Message, Bank.IsTerminal(ex)));
        }
    }
}

public static class Transfers
{
    public static IActorRef Start(ActorSystem system, Bank bank)
    {
        var bankActor = system.ActorOf(Akka.Actor.Props.Create(() => new BankActor(bank)), "bank");
        return WorkflowRegion.Start(system, "transfers", id => TransferActor.Props(id, bankActor),
            message => message switch
            {
                ITransferMessage x => x.TransferId,
                GetState x => x.Id,
                _ => null
            });
    }
}
