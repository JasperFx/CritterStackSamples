using Alba;
using HotelManagement.Infrastructure;
using JasperFx.CommandLine;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Wolverine;

namespace HotelManagement.Specs.Support;

/// <summary>The application under test, started once for every specification.</summary>
public class AppFixture : IAsyncLifetime
{
    public IAlbaHost Host { get; private set; } = null!;

    public ScriptedPaymentGateway Payments { get; } = new();
    public ScriptedEmailGateway Emails { get; } = new();
    public SpecClock Clock { get; } = new();

    public async ValueTask InitializeAsync()
    {
        // Program ends with RunJasperFxCommands(), so tell JasperFx to start the host when Alba builds it
        JasperFxEnvironment.AutoStartHost = true;

        Host = await AlbaHost.For<Program>(x =>
        {
            // Warnings and errors only: a failing specification's own report says what happened
            x.UseSetting("Logging:LogLevel:Default", "Warning");

            x.ConfigureServices(services =>
            {
                services.DisableAllExternalWolverineTransports();

                // One node, no leader election to wait on
                services.MartenDaemonModeIsSolo();
                services.RunWolverineInSoloMode();

                // The application's TimeProvider becomes the specification's clock, so GivenToday and GivenNow set
                // "today" and "now" for the decisions under test. See SpecClock for why this is not Bobcat's
                // services.ShareClock()
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(Clock);

                // The gateways answer what each specification says they answer
                services.RemoveAll<IPaymentGateway>();
                services.AddSingleton<IPaymentGateway>(Payments);
                services.RemoveAll<IEmailGateway>();
                services.AddSingleton<IEmailGateway>(Emails);

                // Under xUnit v3 the test project is the entry assembly, which Wolverine would otherwise adopt as
                // the application assembly, and find no endpoints or handlers in
                services.ConfigureWolverine(opts => opts.ApplicationAssembly = typeof(Program).Assembly);
            });
        });
    }

    public async ValueTask DisposeAsync() => await Host.DisposeAsync();
}

[CollectionDefinition("hotel")]
public class HotelCollection : ICollectionFixture<AppFixture>;
