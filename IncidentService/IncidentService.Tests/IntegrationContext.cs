using Alba;
using JasperFx.CommandLine;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;
using Wolverine.Tracking;

[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace IncidentService.Tests;

#region sample_appfixture_in_incident_service_testing
public class AppFixture : IAsyncLifetime
{
    public IAlbaHost Host { get; private set; } = null!;

    // What the service "sent" to customers
    public RecordingEmailGateway Emails { get; } = new();

    public async ValueTask InitializeAsync()
    {
        // Program ends with RunJasperFxCommands(), so tell JasperFx to start the host
        // when Alba builds it
        JasperFxEnvironment.AutoStartHost = true;

        // This is bootstrapping the actual application using
        // its implied Program.Main() set up
        Host = await AlbaHost.For<Program>(x =>
        {
            x.ConfigureServices(services =>
            {
                // Replace the one thing that reaches outside the service
                services.AddSingleton<IEmailGateway>(Emails);

                // One process runs the async projections in a test run, so skip the
                // election the application's HotCold mode would hold
                services.MartenDaemonModeIsSolo();

                // If wolverine were using Rabbit MQ / SQS / Azure Service Bus,
                // turn that off for now
                services.DisableAllExternalWolverineTransports();

                // Don't wait on leader election in a test run
                // This will *also* deal with Marten's async daemon if you use Wolverine
                // to manage Marten projection distribution
                services.RunWolverineInSoloMode();

                // Under xUnit v3 the test project is the entry assembly, which Wolverine would
                // otherwise adopt as the application assembly -- and find no endpoints or handlers in
                services.ConfigureWolverine(opts => opts.ApplicationAssembly = typeof(Program).Assembly);
            });
        });
    }

    public async ValueTask DisposeAsync() => await Host.DisposeAsync();
}

#endregion

#region sample_integrationcontext_for_integration_service
[CollectionDefinition("integration")]
public class IntegrationCollection : ICollectionFixture<AppFixture>;

[Collection("integration")]
public abstract class IntegrationContext(AppFixture fixture) : IAsyncLifetime
{
    public IAlbaHost Host => fixture.Host;
    public IDocumentStore Store => fixture.Host.DocumentStore();
    public RecordingEmailGateway Emails => fixture.Emails;

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        Emails.Reset();

        // Using Marten, wipe out all data and reset the state, pausing and
        // restarting any async projections around it
        await Host.ResetAllMartenDataAsync();
    }

    // This is required because of the IAsyncLifetime
    // interface. Note that I do *not* tear down database
    // state after the test. That's purposeful
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    public Task<IScenarioResult> Scenario(Action<Scenario> configure) => Host.Scenario(configure);

    // This method allows us to make HTTP calls into our system
    // in memory with Alba, but do so within Wolverine's test support
    // for message tracking to both record outgoing messages and to ensure
    // that any cascaded work spawned by the initial command is completed
    // before passing control back to the calling test
    protected async Task<(ITrackedSession, IScenarioResult)> TrackedHttpCall(Action<Scenario> configuration)
    {
        IScenarioResult result = null!;

        // The outer part is tying into Wolverine's test support
        // to "wait" for all detected message activity to complete
        var tracked = await Host.ExecuteAndWaitAsync(async () =>
        {
            // The inner part here is actually making an HTTP request
            // to the system under test with Alba
            result = await Host.Scenario(configuration);
        });

        return (tracked, result);
    }
}

#endregion
