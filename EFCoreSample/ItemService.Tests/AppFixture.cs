using Alba;
using JasperFx.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;

[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace ItemService.Tests;

public class AppFixture : IAsyncLifetime
{
    public IAlbaHost Host { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        JasperFxEnvironment.AutoStartHost = true;

        Host = await AlbaHost.For<Program>(x => x.ConfigureServices(services =>
        {
            services.DisableAllExternalWolverineTransports();
            services.RunWolverineInSoloMode();

            // Under xUnit v3 the test project is the entry assembly, so say where the handlers are
            services.ConfigureWolverine(opts => opts.ApplicationAssembly = typeof(Program).Assembly);
        }));
    }

    public async ValueTask DisposeAsync() => await Host.DisposeAsync();
}

[CollectionDefinition(nameof(AppCollection))]
public class AppCollection : ICollectionFixture<AppFixture>;

[Collection(nameof(AppCollection))]
public abstract class ItemServiceContext(AppFixture fixture)
{
    protected IAlbaHost Host => fixture.Host;

    protected async Task<T?> Load<TContext, T>(object id) where TContext : Microsoft.EntityFrameworkCore.DbContext where T : class
    {
        using var scope = Host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TContext>();
        return await db.Set<T>().FindAsync([id], TestContext.Current.CancellationToken);
    }
}
