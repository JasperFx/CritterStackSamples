using Alba;
using JasperFx.CommandLine;
using Marten;

[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace TodoWebService.Tests;

public class AppFixture : IAsyncLifetime
{
    public IAlbaHost Host { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        // Program.cs ends with RunJasperFxCommands(), so tell JasperFx to start the host for Alba
        JasperFxEnvironment.AutoStartHost = true;
        Host = await AlbaHost.For<Program>();
    }

    public async ValueTask DisposeAsync() => await Host.DisposeAsync();
}

[CollectionDefinition(nameof(AppCollection))]
public class AppCollection : ICollectionFixture<AppFixture>;

[Collection(nameof(AppCollection))]
public abstract class IntegrationContext(AppFixture fixture) : IAsyncLifetime
{
    protected IAlbaHost Host => fixture.Host;

    // Every test starts from an empty database
    public async ValueTask InitializeAsync() => await Host.CleanAllMartenDataAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
