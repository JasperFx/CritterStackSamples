using Alba;
using JasperFx.CommandLine;
using Marten;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using SagaWorkflows.MoneyTransfer;
using SagaWorkflows.TripBooking;
using Wolverine;
using Wolverine.Runtime;

// Each fixture is the whole application on a database of its own: run one specification at a time
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace SagaWorkflows.Specs;

/// <summary>
/// The application, started with Alba, running one set of its sagas: the document sagas, or the event-sourced sagas on
/// the same messages. The bank, the airline and the rest are the application's own in-memory fakes, so a step that fails
/// there is dead-lettered and its fault comes back to the saga as it would from another service.
/// </summary>
public abstract class WorkflowServices : IAsyncLifetime
{
    public IAlbaHost Host { get; private set; } = null!;

    /// <summary>Document or EventSourced</summary>
    protected abstract string Sagas { get; }

    /// <summary>A database of the fixture's own, apart from SagaWorkflows.Tests' and from the other fixture's</summary>
    protected abstract string Database { get; }

    public async ValueTask InitializeAsync()
    {
        JasperFxEnvironment.AutoStartHost = true;

        Host = await AlbaHost.For<Program>(x =>
        {
            x.UseSetting("Workflows:Sagas", Sagas);
            x.UseSetting("ConnectionStrings:postgres",
                $"Host=localhost;Port=5433;Database={Database};Username=postgres;Password=postgres");

            x.ConfigureServices(services => services.RunWolverineInSoloMode());
        });

        await ResetAsync();
    }

    /// <summary>Every specification starts from empty stores, a bank with no accounts and travel providers with no rules</summary>
    public async Task ResetAsync()
    {
        await Host.ResetAllMartenDataAsync();

        // Nothing a specification left in the inbox, the outbox or the dead letter table reaches the next one
        await Host.Services.GetRequiredService<IWolverineRuntime>().Storage.Admin.ClearAllAsync();

        Host.Services.GetRequiredService<Bank>().Reset();
        Host.Services.GetRequiredService<TravelProviders>().Reset();
    }

    public async ValueTask DisposeAsync() => await Host.DisposeAsync();
}

/// <summary>The workflows as document sagas, as dotnet run starts them</summary>
public class DocumentSagaServices : WorkflowServices
{
    protected override string Sagas => "Document";
    protected override string Database => "sagas_vs_durable_workflows_specs";
}

/// <summary>The same workflows as event-sourced sagas, on the same messages</summary>
public class EventSourcedSagaServices : WorkflowServices
{
    protected override string Sagas => "EventSourced";
    protected override string Database => "sagas_vs_durable_workflows_specs_es";
}

[CollectionDefinition(nameof(DocumentSagaCollection))]
public class DocumentSagaCollection : ICollectionFixture<DocumentSagaServices>;

[CollectionDefinition(nameof(EventSourcedSagaCollection))]
public class EventSourcedSagaCollection : ICollectionFixture<EventSourcedSagaServices>;
