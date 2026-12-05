using Alba;
using JasperFx.CommandLine;
using Microsoft.Extensions.DependencyInjection;

namespace Quickstart.Tests;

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
public abstract class IntegrationContext(AppFixture fixture)
{
    protected IAlbaHost Host => fixture.Host;

    protected T Service<T>() where T : notnull => Host.Services.GetRequiredService<T>();
}
