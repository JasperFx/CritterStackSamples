using Alba;
using EventSourcedSagas.Fulfillment;
using JasperFx.CommandLine;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;
using Wolverine.Runtime;
using Bobcat.CritterStack;

// Every fixture is the whole application on one database: run one specification at a time
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace EventSourcedSagas.Specs;

/// <summary>
/// The application, started once per event store with Alba. The specifications act on it through its message bus, so
/// they run the same handlers, sagas and Wolverine configuration as <c>dotnet run</c> does.
/// </summary>
public abstract class FulfillmentServices : IAsyncLifetime
{
    public const string ServiceName = "fulfillment";

    public IAlbaHost Host { get; private set; } = null!;

    /// <summary>Which event store the application runs on: Marten, Polecat or Fisher</summary>
    protected abstract string EventStore { get; }

    /// <summary>Connection strings and anything else this store's fixture overrides</summary>
    protected virtual void Configure(IWebHostBuilder builder)
    {
    }

    /// <summary>Proves the host really runs on <see cref="EventStore" />: a setting that never arrived would run Marten</summary>
    protected abstract void AssertTheStore(IServiceProvider services);

    public async ValueTask InitializeAsync()
    {
        JasperFxEnvironment.AutoStartHost = true;

        Host = await AlbaHost.For<Program>(x =>
        {
            x.UseSetting("EventStore", EventStore);
            Configure(x);

            x.ConfigureServices(services =>
            {
                // Under the test runner the entry assembly is the test project, so say where the handlers are
                services.ConfigureWolverine(opts => opts.ApplicationAssembly = typeof(Program).Assembly);
                services.RunWolverineInSoloMode();
            });
        });

        AssertTheStore(Host.Services);

        await ResetAsync();
    }

    /// <summary>Every specification starts from empty stores and a working ledger.</summary>
    public async Task ResetAsync()
    {
        await Host.ResetEventStoresAsync();
        await Host.Services.GetRequiredService<IWolverineRuntime>().Storage.Admin.ClearAllAsync();
        Host.Services.GetRequiredService<PaymentLedger>().Available = true;
    }

    public virtual async ValueTask DisposeAsync() => await Host.DisposeAsync();
}

/// <summary>Marten on PostgreSQL, with the gift card's ancillary store beside it</summary>
public class MartenFulfillmentServices : FulfillmentServices
{
    protected override string EventStore => "Marten";

    protected override void AssertTheStore(IServiceProvider services)
        => services.GetService<Marten.IDocumentStore>().ShouldNotBeNull("The application should run on Marten");
}

/// <summary>Polecat on SQL Server</summary>
public class PolecatFulfillmentServices : FulfillmentServices
{
    protected override string EventStore => "Polecat";

    protected override void AssertTheStore(IServiceProvider services)
        => services.GetService<Polecat.IDocumentStore>().ShouldNotBeNull("The application should run on Polecat");
}

/// <summary>Fisher, on a SQLite file of its own</summary>
public class FisherFulfillmentServices : FulfillmentServices
{
    private readonly string _file = Path.Combine(Path.GetTempPath(), $"event_sourced_sagas_{Guid.NewGuid():N}.db");

    protected override string EventStore => "Fisher";

    protected override void Configure(IWebHostBuilder builder)
        => builder.UseSetting("ConnectionStrings:sqlite", $"Data Source={_file}");

    protected override void AssertTheStore(IServiceProvider services)
        => services.GetService<Fisher.IDocumentStore>().ShouldNotBeNull("The application should run on Fisher");

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();

        foreach (var file in Directory.GetFiles(Path.GetDirectoryName(_file)!, Path.GetFileName(_file) + "*"))
        {
            File.Delete(file);
        }
    }
}

[CollectionDefinition(nameof(FulfillmentCollection))]
public class FulfillmentCollection : ICollectionFixture<MartenFulfillmentServices>;

[CollectionDefinition(nameof(PolecatFulfillmentCollection))]
public class PolecatFulfillmentCollection : ICollectionFixture<PolecatFulfillmentServices>;

[CollectionDefinition(nameof(FisherFulfillmentCollection))]
public class FisherFulfillmentCollection : ICollectionFixture<FisherFulfillmentServices>;
