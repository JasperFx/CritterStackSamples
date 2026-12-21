using Alba;
using JasperFx;
using JasperFx.Resources;
using JasperFx.CommandLine;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;

namespace IncidentService.AspireTests;

#region sample_aspire_alba_fixture

public class AppFixture(AspireInfrastructure infrastructure) : IAsyncLifetime
{
    public IAlbaHost Host { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        // Program ends with RunJasperFxCommands(), so tell JasperFx to start the host
        // when Alba builds it
        JasperFxEnvironment.AutoStartHost = true;

        Host = await AlbaHost.For<Program>(x =>
            {
                x.ConfigureServices(services =>
                {
                    services.MartenDaemonModeIsSolo();
                    services.RunWolverineInSoloMode();

                    // No startup gate ran, so build the tables and the queue here
                    services.AddResourceSetupOnStartup();

                    services.ConfigureWolverine(opts => opts.ApplicationAssembly = typeof(Program).Assembly);
                });
            })
            // The same configuration keys that WithReference() sets when Aspire runs the service
            .WithConfiguration("ConnectionStrings:incidents", infrastructure.IncidentsConnectionString)
            .WithConfiguration("ConnectionStrings:rabbitmq", infrastructure.RabbitMqConnectionString);
    }

    public async ValueTask DisposeAsync() => await Host.DisposeAsync();
}

[CollectionDefinition("aspire")]
public class AspireCollection : ICollectionFixture<AppFixture>;

#endregion
