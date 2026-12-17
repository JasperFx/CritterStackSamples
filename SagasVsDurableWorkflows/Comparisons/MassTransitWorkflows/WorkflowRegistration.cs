using MassTransitWorkflows.MoneyTransfer;
using MassTransitWorkflows.OrderApproval;
using MassTransitWorkflows.Polling;

namespace MassTransitWorkflows;

// What a host needs beyond the state machines and consumers: register each one with its saga repository, a message
// scheduler for the timeouts, and the retry policy. In production the repository would be EF Core, Marten or Redis
// and the transport a real broker; here it is all in memory
public static class WorkflowRegistration
{
    public static void AddWorkflows(this IBusRegistrationConfigurator bus)
    {
        bus.AddSagaStateMachine<OrderStateMachine, OrderState>().InMemoryRepository();
        bus.AddSagaStateMachine<TransferStateMachine, TransferState>().InMemoryRepository();
        bus.AddSagaStateMachine<ExportWatchStateMachine, ExportWatchState>().InMemoryRepository();

        bus.AddConsumer<StorefrontConsumer>();
        bus.AddConsumer<BankConsumer>();
        bus.AddConsumer<ReportingConsumer>();

        bus.AddDelayedMessageScheduler();

        // Two retries, except for the failures that aren't worth retrying
        bus.AddConfigureEndpointsCallback((_, _, endpoint) => endpoint.UseMessageRetry(retry =>
        {
            retry.Immediate(2);
            retry.Ignore<InsufficientFundsException>();
            retry.Ignore<AccountClosedException>();
        }));
    }

    public static void UseWorkflows(this IInMemoryBusFactoryConfigurator bus, IBusRegistrationContext context)
    {
        bus.UseDelayedMessageScheduler();
        bus.ConfigureEndpoints(context);
    }
}
