using Alba;
using JasperFx.CommandLine;
using Marten;
using Microsoft.AspNetCore.Hosting;
using Wolverine;

[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace ServerlessWithOutbox.Tests;

/// <summary>
/// The application with Pub/Sub stubbed out, so the tests need only PostgreSQL. What Pub/Sub does with a
/// published message, and the push back into the application, is serverless-smoke.sh's job.
/// </summary>
public class AppFixture : IAsyncLifetime
{
    public IAlbaHost Host { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        JasperFxEnvironment.AutoStartHost = true;

        Host = await AlbaHost.For<Program>(x =>
        {
            x.UseEnvironment("Development");
            x.ConfigureServices(services => services.DisableAllExternalWolverineTransports());
        });

        await Host.CleanAllMartenDataAsync();
    }

    public async ValueTask DisposeAsync() => await Host.DisposeAsync();
}

[CollectionDefinition(nameof(AppCollection))]
public class AppCollection : ICollectionFixture<AppFixture>;
