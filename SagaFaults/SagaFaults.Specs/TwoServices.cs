using Alba;
using JasperFx.CommandLine;
using JasperFx.Core;
using Marten;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using SagaFaults.Orders;
using Wolverine;
using Wolverine.Runtime;
using System.Net;
using System.Net.Sockets;

// Each fixture is two services on TCP ports of their own, on one PostgreSQL server: run one specification at a time
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace SagaFaults.Specs;

/// <summary>
/// The orders and inventory services, both started in this test process with Alba, talking over TCP as they do with
/// <c>dotnet run</c>. Each fixture has a database of its own, where each service has its own schema, inbox and outbox.
/// </summary>
public abstract class TwoServices : IAsyncLifetime
{
    public const string OrdersName = "orders";
    public const string InventoryName = "inventory";

    public IAlbaHost Orders { get; private set; } = null!;
    public IAlbaHost Inventory { get; private set; } = null!;

    public int OrdersPort { get; } = freePort();
    public int InventoryPort { get; } = freePort();

    public Uri OrdersUri => new($"tcp://localhost:{OrdersPort}");

    private static int freePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    /// <summary>The fixture's own database, so the fixtures' sagas and dead letters never meet</summary>
    protected abstract string Database { get; }

    /// <summary>Which version of the Order saga the orders service runs: FaultHandling or Compensating</summary>
    protected abstract string Saga { get; }

    /// <summary>Anything only this fixture's orders service has</summary>
    protected virtual void ConfigureOrders(WolverineOptions opts)
    {
    }

    /// <summary>Anything only this fixture's inventory service has</summary>
    protected virtual void ConfigureInventory(WolverineOptions opts)
    {
    }

    public async ValueTask InitializeAsync()
    {
        JasperFxEnvironment.AutoStartHost = true;

        Inventory = await AlbaHost.For<SagaFaults.Inventory.Program>(x =>
            configure(x, typeof(SagaFaults.Inventory.Program), ConfigureInventory));

        Orders = await startOrdersAsync();

        await ResetAsync();
    }

    /// <summary>
    /// A real restart of the orders service. Its host is stopped and disposed, and a new one is started against the same
    /// database and port, so whatever the old one left in its inbox and outbox is all the new one has.
    /// </summary>
    public async Task RestartOrdersAsync()
    {
        await Orders.DisposeAsync();
        Orders = await startOrdersAsync();
    }

    private async Task<IAlbaHost> startOrdersAsync()
        => await AlbaHost.For<SagaFaults.Orders.Program>(x =>
        {
            x.UseSetting("Orders:Saga", Saga);
            configure(x, typeof(SagaFaults.Orders.Program), ConfigureOrders);
        });

    private void configure(IWebHostBuilder builder, Type program, Action<WolverineOptions> configure)
    {
        builder.UseSetting("ConnectionStrings:postgres",
            $"Host=localhost;Port=5433;Database={Database};Username=postgres;Password=postgres");
        builder.UseSetting("Ports:Orders", OrdersPort.ToString());
        builder.UseSetting("Ports:Inventory", InventoryPort.ToString());

        builder.ConfigureServices(services =>
        {
            services.ConfigureWolverine(opts =>
            {
                // Under the test runner the entry assembly is the test project, so say where the handlers are
                opts.ApplicationAssembly = program.Assembly;
                configure(opts);
            });

            services.RunWolverineInSoloMode();
        });
    }

    /// <summary>Every specification starts from empty stores and a working ledger.</summary>
    public async Task ResetAsync()
    {
        await Orders.ResetAllMartenDataAsync();
        await Inventory.ResetAllMartenDataAsync();

        // Nothing a specification left in an inbox, outbox or dead letter table reaches the next one
        await Orders.Services.GetRequiredService<IWolverineRuntime>().Storage.Admin.ClearAllAsync();
        await Inventory.Services.GetRequiredService<IWolverineRuntime>().Storage.Admin.ClearAllAsync();

        Orders.Services.GetRequiredService<Ledger>().Available = true;
    }

    public async ValueTask DisposeAsync()
    {
        await Orders.DisposeAsync();
        await Inventory.DisposeAsync();
    }
}

/// <summary>The Order saga that hears about its failed steps through Fault&lt;T&gt;</summary>
public class FaultHandlingServices : TwoServices
{
    protected override string Database => "saga_faults_fault_handling";
    protected override string Saga => "FaultHandling";
}

/// <summary>
/// The fault-handling saga again, on services of their own, because these specifications crash and restart a service.
/// A restart recovers the inbox and outbox on the durability agent's next pass: look every second rather than every five
/// </summary>
public class DurableFaultServices : FaultHandlingServices
{
    protected override string Database => "saga_faults_durable";

    protected override void ConfigureOrders(WolverineOptions opts) => opts.Durability.ScheduledJobPollingTime = 1.Seconds();

    protected override void ConfigureInventory(WolverineOptions opts) => opts.Durability.ScheduledJobPollingTime = 1.Seconds();
}

/// <summary>
/// The same, with fault events switched on in inventory: its own Fault&lt;ReserveInventory&gt; route to the durable
/// "fault-audit" queue is used as well as the address the saga asked for, so one dead letter has two faults to write
/// </summary>
public class DurableFaultEventServices : DurableFaultServices
{
    protected override string Database => "saga_faults_durable_events";

    protected override void ConfigureInventory(WolverineOptions opts)
    {
        base.ConfigureInventory(opts);
        opts.PublishFaultEvents();
    }
}

/// <summary>The Order saga that compensates, as the orders service runs it by default</summary>
public class CompensationServices : TwoServices
{
    protected override string Database => "saga_faults_compensation";
    protected override string Saga => "Compensating";
}

[CollectionDefinition(nameof(FaultHandlingCollection))]
public class FaultHandlingCollection : ICollectionFixture<FaultHandlingServices>;

[CollectionDefinition(nameof(DurableFaultCollection))]
public class DurableFaultCollection : ICollectionFixture<DurableFaultServices>;

[CollectionDefinition(nameof(DurableFaultEventCollection))]
public class DurableFaultEventCollection : ICollectionFixture<DurableFaultEventServices>;

[CollectionDefinition(nameof(CompensationCollection))]
public class CompensationCollection : ICollectionFixture<CompensationServices>;
