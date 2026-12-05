extern alias PublisherApp;
extern alias ConsumerApp;

using Alba;
using JasperFx.CommandLine;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace AspireWithKafka.Tests;

/// <summary>
/// Runs both services in process, the way the AppHost would run them, but against the repository's
/// docker-compose Kafka instead of one the AppHost starts
/// </summary>
public class AppFixture : IAsyncLifetime
{
    // Under Aspire, WithReference(kafka) injects the bootstrap servers as ConnectionStrings__kafka
    private const string Kafka = "localhost:9092";

    public IAlbaHost Publisher { get; private set; } = null!;
    public IAlbaHost Consumer { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        JasperFxEnvironment.AutoStartHost = true;

        Consumer = await AlbaHost.For<ConsumerApp::Program>()
            .WithConfiguration("ConnectionStrings:kafka", Kafka);

        Publisher = await AlbaHost.For<PublisherApp::Program>(builder =>
            {
                // The tests publish their own orders, so the once-a-second loop stays out of them
                builder.ConfigureTestServices(services =>
                {
                    var loop = services.Single(x =>
                        x.ImplementationType == typeof(PublisherApp::AspireWithKafka.Publisher.PublisherService));
                    services.Remove(loop);
                });
            })
            .WithConfiguration("ConnectionStrings:kafka", Kafka);
    }

    public async ValueTask DisposeAsync()
    {
        await Publisher.DisposeAsync();
        await Consumer.DisposeAsync();
    }
}

[CollectionDefinition(nameof(AppCollection))]
public class AppCollection : ICollectionFixture<AppFixture>;
