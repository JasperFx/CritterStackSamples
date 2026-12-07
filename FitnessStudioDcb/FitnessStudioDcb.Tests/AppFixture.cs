using Alba;
using JasperFx.CommandLine;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;

[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace FitnessStudioDcb.Tests;

public class AppFixture : IAsyncLifetime
{
    public IAlbaHost Host { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        // Program ends with RunJasperFxCommands(), so tell JasperFx to start the host when Alba builds it
        JasperFxEnvironment.AutoStartHost = true;

        Host = await AlbaHost.For<Program>(x =>
        {
            x.ConfigureServices(services =>
            {
                services.DisableAllExternalWolverineTransports();

                // One node, no leader election to wait on
                services.MartenDaemonModeIsSolo();
                services.RunWolverineInSoloMode();

                // Under xUnit v3 the test project is the entry assembly, which Wolverine would otherwise adopt as
                // the application assembly -- and find no endpoints or handlers in
                services.ConfigureWolverine(opts => opts.ApplicationAssembly = typeof(Program).Assembly);
            });
        });
    }

    public async ValueTask DisposeAsync() => await Host.DisposeAsync();
}

[CollectionDefinition("integration")]
public class IntegrationCollection : ICollectionFixture<AppFixture>;
