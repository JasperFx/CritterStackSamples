using Alba;
using JasperFx.CommandLine;

[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace AspireWithLocalStack.Tests;

/// <summary>
/// Runs the pinger in process, the way the AppHost would run it, but against the repository's
/// docker-compose LocalStack instead of one the AppHost starts
/// </summary>
public class AppFixture : IAsyncLifetime
{
    public IAlbaHost Host { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        JasperFxEnvironment.AutoStartHost = true;

        // Under Aspire, WithReference(aws) injects LocalStack's endpoint as ConnectionStrings__aws
        Host = await AlbaHost.For<Program>()
            .WithConfiguration("ConnectionStrings:aws", "http://localhost:4566");
    }

    public async ValueTask DisposeAsync() => await Host.DisposeAsync();
}

[CollectionDefinition(nameof(AppCollection))]
public class AppCollection : ICollectionFixture<AppFixture>;
