using Alba;
using JasperFx.CommandLine;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;
using Wolverine.Persistence.Durability;

[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace OrderSagaSample.Tests;

public class AppFixture : IAsyncLifetime
{
    public IAlbaHost Host { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        JasperFxEnvironment.AutoStartHost = true;

        Host = await AlbaHost.For<Program>(x => x.ConfigureServices(services =>
        {
            // Under the test runner the entry assembly is this test project, so say where the handlers are
            services.ConfigureWolverine(opts => opts.ApplicationAssembly = typeof(Program).Assembly);
        }));

        // Start clean: no orders, and no OrderTimeout left scheduled by an earlier run
        await Host.CleanAllMartenDataAsync();
        await Host.Services.GetRequiredService<IMessageStore>().Admin.ClearAllAsync();
    }

    public async ValueTask DisposeAsync() => await Host.DisposeAsync();
}

[CollectionDefinition(nameof(AppCollection))]
public class AppCollection : ICollectionFixture<AppFixture>;
