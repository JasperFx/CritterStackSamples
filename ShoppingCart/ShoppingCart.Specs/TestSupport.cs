using Alba;
using JasperFx.CommandLine;
using Wolverine;

namespace ShoppingCart.Specs;

/// <summary>
/// The application under test: its own host, configured as it is in production and started once for
/// every specification. Alba needs the application's Program to be public, so the application
/// declares <c>public partial class Program;</c>.
/// </summary>
/// <remarks>
/// The specifications use the application's own database and schema, so the data a failing
/// specification leaves behind is where a developer would look for it. They also use the real Kafka
/// from the repository's docker-compose.yml (<c>docker compose up -d kafka</c>): the listeners start, a
/// published cart really goes to its topic, and each translation has an example that arrives through
/// the topic the outside system writes to.
/// </remarks>
public class AppFixture : IAsyncLifetime
{
    public IAlbaHost Host { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        // Program.cs ends with RunJasperFxCommands: start the host rather than look for a command
        JasperFxEnvironment.AutoStartHost = true;

        Host = await AlbaHost.For<Program>(x => x.ConfigureServices(services =>
        {
            // The event store's projections run as Wolverine agents (UseWolverineManagedEventSubscriptionDistribution):
            // Wolverine in solo mode runs every one of them in this process. No store-side daemon here:
            // MartenDaemonModeIsSolo() would hide Wolverine's projection coordinator from the reset
            services.RunWolverineInSoloMode();

            // Under xUnit v3 the test project is the entry assembly, which Wolverine would otherwise
            // adopt as the application assembly, and then find no handlers or endpoints in
            services.ConfigureWolverine(opts => opts.ApplicationAssembly = typeof(Program).Assembly);
        }));
    }

    public async ValueTask DisposeAsync()
    {
        if (Host is not null) await Host.DisposeAsync();
    }
}

/// <summary>
/// Every specification shares the one host and runs one at a time, because each resets the event store.
/// </summary>
[CollectionDefinition("ShoppingCart")]
public class ShoppingCartCollection : ICollectionFixture<AppFixture>;

/// <summary>
/// The base of every specification: the Given/When/Then vocabulary, and a reset before each test.
/// ResetAsync resets the event store and Wolverine's persisted envelopes, so each specification starts
/// from an empty store. Nothing is torn down afterwards, on purpose.
/// </summary>
/// <remarks>
/// The cart published to the order system goes to a topic marked <c>.ExternalSystem("Order system")</c>, so a
/// tracked act counts it as done once it is on the topic, and nothing in this application listens to it.
/// </remarks>
[Collection("ShoppingCart")]
public abstract class ShoppingCartSpec(AppFixture app) : WolverineSpec(app.Host), IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

/// <summary>
/// The base of a specification whose act is an HTTP request or a query: the same host through Alba, with
/// WhenPosted, WhenReading and the response assertions of WolverineFx.Bobcat.Http, and the same reset.
/// </summary>
[Collection("ShoppingCart")]
public abstract class ShoppingCartHttpSpec(AppFixture app) : WolverineHttpSpec(app.Host), IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
