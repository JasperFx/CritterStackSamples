using MassTransit;
using MassTransit.Testing;
using MassTransitWorkflows.MoneyTransfer;
using MassTransitWorkflows.OrderApproval;
using MassTransitWorkflows.Polling;
using Microsoft.Extensions.DependencyInjection;

namespace MassTransitWorkflows.Tests;

/// <summary>
/// MassTransit's test harness: a real bus on the in-memory transport, with the sagas in in-memory repositories and the
/// consumers in the loop. It records what was published and consumed, and its assertions wait for it. It can't move
/// time, so the tests shrink the waits through each saga's settings and wait in real time
/// </summary>
public abstract class HarnessContext : IAsyncLifetime
{
    protected readonly Storefront Store = new();
    protected readonly Bank Bank = new();
    protected readonly FakeReportingApi Api = new();

    private ServiceProvider _provider = null!;
    protected ITestHarness Harness { get; private set; } = null!;

    protected virtual OrderSettings OrderSettings => new();
    protected virtual ExportWatchSettings ExportWatchSettings => new();

    public async ValueTask InitializeAsync()
    {
        _provider = new ServiceCollection()
            .AddSingleton(Store)
            .AddSingleton(Bank)
            .AddSingleton<IReportingApi>(Api)
            .AddSingleton(TimeProvider.System)
            .AddSingleton(OrderSettings)
            .AddSingleton(ExportWatchSettings)
            .AddMassTransitTestHarness(bus =>
            {
                bus.AddWorkflows();
                bus.UsingInMemory((context, config) => config.UseWorkflows(context));
            })
            .BuildServiceProvider(true);

        Harness = _provider.GetRequiredService<ITestHarness>();
        await Harness.Start();
    }

    public async ValueTask DisposeAsync() => await _provider.DisposeAsync();

    protected ISagaStateMachineTestHarness<TMachine, TState> Saga<TMachine, TState>()
        where TMachine : class, SagaStateMachine<TState> where TState : class, SagaStateMachineInstance
        => Harness.GetSagaStateMachineHarness<TMachine, TState>();
}
