using Alba;
using JasperFx.CommandLine;

[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace AspireWithPulsar.Tests;

/// <summary>
/// Runs the pinger in process, the way the AppHost would run it, but against the repository's
/// docker-compose Pulsar broker instead of one the AppHost starts
/// </summary>
public class AppFixture : IAsyncLifetime
{
    public IAlbaHost Host { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        JasperFxEnvironment.AutoStartHost = true;

        // Under Aspire, WithReference(pulsar) injects this value as ConnectionStrings__pulsar
        Host = await AlbaHost.For<Program>()
            .WithConfiguration("ConnectionStrings:pulsar", "pulsar://localhost:6650");
    }

    public async ValueTask DisposeAsync() => await Host.DisposeAsync();
}

[CollectionDefinition(nameof(AppCollection))]
public class AppCollection : ICollectionFixture<AppFixture>;
