using Alba;
using JasperFx.CommandLine;
using Marten;
using ProcessManagerViaHandlers.OrderFulfillment;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;
using Wolverine.Persistence.Durability;
using Wolverine.Tracking;

[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace ProcessManagerViaHandlers.Tests;

public class AppFixture : IAsyncLifetime
{
    public IAlbaHost Host { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        JasperFxEnvironment.AutoStartHost = true;

        Host = await AlbaHost.For<Program>(x =>
        {
            x.ConfigureServices(services =>
            {
                // Strip any external transports; this sample only exercises local handlers.
                services.DisableAllExternalWolverineTransports();

                // One node, no leader election to wait on: the test host owns the durability agents
                // and the (inline) projections from the moment it starts
                services.MartenDaemonModeIsSolo();
                services.RunWolverineInSoloMode();

                // Under the test runner the entry assembly is the test project, which Wolverine would
                // otherwise adopt as the application assembly -- and find no handlers in
                services.ConfigureWolverine(opts => opts.ApplicationAssembly = typeof(Program).Assembly);
            });
        });
    }

    /// <summary>
    ///     The Marten data and Wolverine's persisted messages. The start handler schedules a 15 minute
    ///     <c>PaymentTimeout</c> that outlives the test that scheduled it: left in the inbox, it fires in
    ///     a later test, after its stream was wiped, and its handler gets no state.
    /// </summary>
    public async Task ResetAsync()
    {
        await Host.ResetAllMartenDataAsync();
        await Host.Services.GetRequiredService<IMessageStore>().Admin.ClearAllAsync();
    }

    public async ValueTask DisposeAsync() => await Host.DisposeAsync();
}

[CollectionDefinition("integration")]
public class IntegrationCollection : ICollectionFixture<AppFixture>;

[Collection("integration")]
public abstract class IntegrationContext(AppFixture fixture) : IAsyncLifetime
{
    public IAlbaHost Host => fixture.Host;
    public IDocumentStore Store => fixture.Host.DocumentStore();

    /// <summary>Send a message, and wait for it and everything it cascaded to be handled</summary>
    protected Task<ITrackedSession> Run(object message)
        => Host.TrackActivity().Timeout(TimeSpan.FromSeconds(30)).InvokeMessageAndWaitAsync(message);

    protected async Task<IReadOnlyList<object>> EventsFor(Guid id)
    {
        await using var session = Store.QuerySession();
        var events = await session.Events.FetchStreamAsync(id, token: TestContext.Current.CancellationToken);
        return events.Select(x => x.Data).ToList();
    }

    protected async Task<OrderFulfillmentState?> StateOf(Guid id)
    {
        // FetchLatest() is on the writing session's event store
        await using var session = Store.LightweightSession();
        return await session.Events.FetchLatest<OrderFulfillmentState>(id, TestContext.Current.CancellationToken);
    }

    async ValueTask IAsyncLifetime.InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
