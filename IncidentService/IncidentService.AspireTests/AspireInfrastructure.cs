extern alias AppHost;

using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using IncidentService.AspireTests;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

#region sample_aspire_assembly_fixture

// One AppHost, and one set of containers, for every test in the assembly
[assembly: AssemblyFixture(typeof(AspireInfrastructure))]

#endregion

[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace IncidentService.AspireTests;

#region sample_aspire_infrastructure

public class AspireInfrastructure : IAsyncLifetime
{
    private DistributedApplication? _app;

    public string IncidentsConnectionString { get; private set; } = null!;
    public string RabbitMqConnectionString { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        // The first run pulls the container images, so allow for a slow start
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));

        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<AppHost::Projects.IncidentService_AppHost>(timeout.Token);

        // Keep the container logs, and the health check failures logged while
        // the containers start, out of the test output
        appHost.Services.AddLogging(logging => logging
            .SetMinimumLevel(LogLevel.Warning)
            .AddFilter("IncidentService.AppHost.Resources", LogLevel.None)
            .AddFilter("Microsoft.Extensions.Diagnostics.HealthChecks", LogLevel.None));

        // The tests run the incident service in process, so Aspire only starts the containers.
        // That takes out both services and the startup gate, which is a project resource too
        foreach (var project in appHost.Resources.OfType<ProjectResource>().ToArray())
        {
            appHost.Resources.Remove(project);
        }

        _app = await appHost.BuildAsync(timeout.Token);
        await _app.StartAsync(timeout.Token);

        // Wait on the database, not the server. The server is healthy before the database exists
        await _app.ResourceNotifications.WaitForResourceHealthyAsync("incidents", timeout.Token);
        await _app.ResourceNotifications.WaitForResourceHealthyAsync("rabbitmq", timeout.Token);

        IncidentsConnectionString = (await _app.GetConnectionStringAsync("incidents", timeout.Token))!;
        RabbitMqConnectionString = (await _app.GetConnectionStringAsync("rabbitmq", timeout.Token))!;
    }

    public async ValueTask DisposeAsync()
    {
        // Stops the AppHost and removes its containers
        if (_app != null) await _app.DisposeAsync();
    }
}

#endregion
