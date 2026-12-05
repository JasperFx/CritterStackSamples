using Alba;
using JasperFx.CommandLine;

[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace AspireWithPubsub.Tests;

/// <summary>
/// Runs the pinger in process, the way the AppHost would run it, but against the repository's
/// docker-compose Pub/Sub emulator instead of one the AppHost starts
/// </summary>
public class AppFixture : IAsyncLifetime
{
    public IAlbaHost Host { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        JasperFxEnvironment.AutoStartHost = true;

        // Under Aspire, WithReference(pubsub) injects the emulator's endpoint as ConnectionStrings__pubsub
        Host = await AlbaHost.For<Program>()
            .WithConfiguration("ConnectionStrings:pubsub", "localhost:8085");
    }

    public async ValueTask DisposeAsync() => await Host.DisposeAsync();
}

[CollectionDefinition(nameof(AppCollection))]
public class AppCollection : ICollectionFixture<AppFixture>;
