extern alias PingerApp;
extern alias PongerApp;

using Alba;
using JasperFx.CommandLine;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace AspireWithRabbitMq.Tests;

/// <summary>
/// Runs both services in process, the way the AppHost would run them, but against the repository's
/// docker-compose RabbitMQ instead of one the AppHost starts
/// </summary>
public class AppFixture : IAsyncLifetime
{
    // Under Aspire, WithReference(rabbitmq) injects the broker's URI as ConnectionStrings__rabbitmq
    private const string RabbitMq = "amqp://guest:guest@localhost:5672";

    public IAlbaHost Pinger { get; private set; } = null!;
    public IAlbaHost Ponger { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        JasperFxEnvironment.AutoStartHost = true;

        Ponger = await AlbaHost.For<PongerApp::Program>()
            .WithConfiguration("ConnectionStrings:rabbitmq", RabbitMq);

        Pinger = await AlbaHost.For<PingerApp::Program>(builder =>
            {
                // The tests send their own pings, so the once-a-second loop stays out of them
                builder.ConfigureTestServices(services =>
                {
                    var loop = services.Single(x => x.ImplementationType == typeof(PingerApp::AspireWithRabbitMq.Pinger.PingerService));
                    services.Remove(loop);
                });
            })
            .WithConfiguration("ConnectionStrings:rabbitmq", RabbitMq);
    }

    public async ValueTask DisposeAsync()
    {
        await Pinger.DisposeAsync();
        await Ponger.DisposeAsync();
    }
}

[CollectionDefinition(nameof(AppCollection))]
public class AppCollection : ICollectionFixture<AppFixture>;
