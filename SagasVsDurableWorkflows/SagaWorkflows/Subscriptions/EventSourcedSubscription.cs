using Wolverine;

namespace SagaWorkflows.Subscriptions;

// The same subscription as an event-sourced saga, on the same messages: run it with Workflows:Sagas set to EventSourced.
// Wolverine keeps the latest billing timeout's id as an event of its own on the saga's stream
// (wolverine_saga_timeout_scheduled), so the history shows every reschedule.

public record SubscriptionStarted(Guid SubscriptionId, string CustomerId, TimeSpan BillingPeriod, int MaxBillingPeriods,
    decimal Charge);

public record TrialOver;

public record CustomerCharged(int Period, decimal Amount);

public record BillingChargeUpdated(decimal Amount);

public record PlanChanged(decimal Charge, TimeSpan BillingPeriod);

public record SubscriptionCancelled;

public record SubscriptionRanOut;

[SagaMissing(SagaMissingBehavior.Discard)]
public class EventSourcedSubscription : EventSourcedSaga
{
    public Guid Id { get; set; }
    public string CustomerId { get; set; } = "";
    public TimeSpan BillingPeriod { get; set; }
    public int MaxBillingPeriods { get; set; }

    public bool InTrial { get; set; } = true;
    public int BillingPeriodNumber { get; set; } = 1;
    public decimal BillingPeriodCharge { get; set; }
    public decimal TotalCharged { get; set; }

    public static (SubscriptionStarted, OutgoingMessages) Start(StartSubscription command)
        => (new SubscriptionStarted(command.SubscriptionId, command.CustomerId, command.BillingPeriod,
                command.MaxBillingPeriods, command.InitialCharge),
            [
                new SendEmail(command.SubscriptionId, command.CustomerId, EmailKind.Welcome),
                new TrialEnded(command.SubscriptionId, command.TrialPeriod)
            ]);

    // Events for the stream, and messages to send
    public (IEnumerable<object>, OutgoingMessages) Handle(TrialEnded ended)
    {
        var (events, messages) = chargeOrFinish();
        return ([new TrialOver(), ..events], messages);
    }

    public (IEnumerable<object>, OutgoingMessages) Handle(BillingPeriodEnded ended) => chargeOrFinish();

    public (IEnumerable<object>, OutgoingMessages) Handle(CancelSubscription cancel)
        => ([new SubscriptionCancelled(), new SagaCompleted()],
            [new SendEmail(Id, CustomerId, InTrial ? EmailKind.CancelledDuringTrial : EmailKind.SubscriptionFinished)]);

    public BillingChargeUpdated Handle(UpdateBillingCharge update) => new(update.Amount);

    public (PlanChanged, BillingPeriodEnded) Handle(ChangePlan change)
        => (new PlanChanged(change.Charge, change.BillingPeriod),
            new BillingPeriodEnded(Id, BillingPeriodNumber, change.BillingPeriod));

    private (IEnumerable<object>, OutgoingMessages) chargeOrFinish()
    {
        if (BillingPeriodNumber > MaxBillingPeriods)
        {
            return ([new SubscriptionRanOut(), new SagaCompleted()], [new SendEmail(Id, CustomerId, EmailKind.SubscriptionOver)]);
        }

        return ([new CustomerCharged(BillingPeriodNumber, BillingPeriodCharge)],
        [
            new ChargeCustomer(Id, CustomerId, BillingPeriodNumber, BillingPeriodCharge),
            new BillingPeriodEnded(Id, BillingPeriodNumber + 1, BillingPeriod)
        ]);
    }

    public void Apply(SubscriptionStarted e)
    {
        Id = e.SubscriptionId;
        CustomerId = e.CustomerId;
        BillingPeriod = e.BillingPeriod;
        MaxBillingPeriods = e.MaxBillingPeriods;
        BillingPeriodCharge = e.Charge;
    }

    public void Apply(TrialOver e) => InTrial = false;

    public void Apply(CustomerCharged e)
    {
        TotalCharged += e.Amount;
        BillingPeriodNumber = e.Period + 1;
    }

    public void Apply(BillingChargeUpdated e) => BillingPeriodCharge = e.Amount;

    public void Apply(PlanChanged e)
    {
        BillingPeriodCharge = e.Charge;
        BillingPeriod = e.BillingPeriod;
    }
}
