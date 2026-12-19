using Alba;
using Alba.Pooling;
using IncidentService.Tests;
using JasperFx.CommandLine;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;
using Wolverine.Tracking;

// One pool of hosts for the whole test assembly
[assembly: AssemblyFixture(typeof(IncidentService.ParallelTests.IncidentHosts))]

namespace IncidentService.ParallelTests;

#region sample_incident_host_pool

/// <summary>
/// Up to four copies of the application, each with a Marten schema and an email gateway of its
/// own. A test rents one, has it to itself, and returns it; the pool wipes its data on the way back.
/// </summary>
public class IncidentHosts : IAsyncLifetime
{
    public AlbaHostPool<RecordingEmailGateway> Pool { get; }

    public IncidentHosts()
    {
        // Program ends with RunJasperFxCommands(), so tell JasperFx to start the host
        // when Alba builds it
        JasperFxEnvironment.AutoStartHost = true;

        Pool = new AlbaHostPool<RecordingEmailGateway>(async (slot, _) =>
        {
            // This host's stand-in for the email provider. Tests reach it through lease.State
            var emails = new RecordingEmailGateway();

            var host = await AlbaHost.For<Program>(x => x.ConfigureServices(services =>
                {
                    services.AddSingleton<IEmailGateway>(emails);
                    services.MartenDaemonModeIsSolo();
                    services.DisableAllExternalWolverineTransports();
                    services.RunWolverineInSoloMode();
                    services.ConfigureWolverine(opts => opts.ApplicationAssembly = typeof(Program).Assembly);
                }))

                // Program.cs reads this: incidents_0, incidents_1... in the one database
                .WithConfiguration("Marten:Schema", $"incidents_{slot.Index}");

            return (host, emails);
        }, new AlbaHostPoolOptions<RecordingEmailGateway>
        {
            MaxHosts = 4,

            // Each host creates its schema as it starts. One at a time, so that two
            // of them don't race to create the database itself
            MaxConcurrentStarts = 1,

            // After every test: stop the async daemon, wipe this host's schema, start it again
            OnReturn = async (host, emails) =>
            {
                emails.Reset();
                await host.ResetAllMartenDataAsync();
            }
        });
    }

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => Pool.DisposeAsync();
}

#endregion

#region sample_pooled_context

/// <summary>
/// What every test in this project starts from: a host of its own for the length of the test.
/// </summary>
public abstract class PooledContext(IncidentHosts hosts) : IAsyncLifetime
{
    private AlbaHostLease<RecordingEmailGateway> _lease = null!;

    protected IAlbaHost Host => _lease;
    protected RecordingEmailGateway Emails => _lease.State;

    public async ValueTask InitializeAsync()
    {
        // The pool names a lease after its caller. This base class rents for every
        // test, so pass the test's own name for the pool's timeout message
        _lease = await hosts.Pool.RentAsync(TestContext.Current.CancellationToken,
            caller: TestContext.Current.Test?.TestDisplayName ?? "");
    }

    // Returning the lease runs OnReturn, then the host goes to the next test waiting
    public ValueTask DisposeAsync() => _lease.DisposeAsync();

    protected async Task<(ITrackedSession, IScenarioResult)> TrackedHttpCall(Action<Scenario> configuration)
    {
        IScenarioResult result = null!;
        var tracked = await Host.ExecuteAndWaitAsync(async () => { result = await Host.Scenario(configuration); });
        return (tracked, result);
    }
}

#endregion
