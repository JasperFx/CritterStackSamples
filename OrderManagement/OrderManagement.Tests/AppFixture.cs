using Alba;
using JasperFx.CommandLine;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Orders.PurchaseOrders;
using RetailClient.Shopping;
using Wolverine;
using Wolverine.Persistence.Durability;
using Wolverine.RabbitMQ;

[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace OrderManagement.Tests;

/// <summary>
/// Both services, in this one process, talking to each other through a real RabbitMQ broker
/// </summary>
public class AppFixture : IAsyncLifetime
{
    public IAlbaHost Orders { get; private set; } = null!;
    public IAlbaHost RetailClient { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        JasperFxEnvironment.AutoStartHost = true;

        // Both applications have a Program class in the global namespace, so each host is named by a type
        // from its own assembly instead. Orders first: it declares the exchanges
        Orders = await start<PurchaseOrder>();
        RetailClient = await start<OrderBoard>();

        await Orders.CleanAllMartenDataAsync();
        await Orders.Services.GetRequiredService<IMessageStore>().Admin.ClearAllAsync();
    }

    private static async Task<IAlbaHost> start<T>() where T : class
        => await AlbaHost.For<T>(x => x.ConfigureServices(services =>
        {
            services.ConfigureWolverine(opts =>
            {
                // Under the test runner the entry assembly is this test project, so say where the handlers are
                opts.ApplicationAssembly = typeof(T).Assembly;

                // Nothing left in the queues from an earlier run
                opts.ConfigureRabbitMq().AutoPurgeOnStartup();
            });
        }));

    public async ValueTask DisposeAsync()
    {
        await RetailClient.DisposeAsync();
        await Orders.DisposeAsync();
    }
}

[CollectionDefinition(nameof(AppCollection))]
public class AppCollection : ICollectionFixture<AppFixture>;
