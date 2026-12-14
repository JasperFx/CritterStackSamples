using JasperFx;
using JasperFx.Core;
using Marten;
using Npgsql;
using SagaWorkflows;
using Wolverine;
using Wolverine.ErrorHandling;
using Wolverine.Http;
using Wolverine.Marten;

var builder = WebApplication.CreateBuilder(args);

// Every saga in this sample is a Marten document, or a Marten event stream
var connectionString = builder.Configuration.GetConnectionString("postgres")
                       ?? throw new InvalidOperationException("No ConnectionStrings:postgres configured");

builder.Services.AddMarten(opts =>
    {
        opts.Connection(connectionString);
        opts.DatabaseSchemaName = "saga_workflows";
        opts.DisableNpgsqlLogging = true;

        // Create the sagas_vs_durable_workflows database itself if it isn't there yet
        opts.CreateDatabasesForTenants(c =>
            c.MaintenanceDatabase(new NpgsqlConnectionStringBuilder(connectionString) { Database = "postgres" }.ConnectionString)
                .ForTenant()
                .CheckAgainstPgDatabase());
    })
    // Marten stores the sagas, and is the transactional inbox and outbox
    .IntegrateWithWolverine()
    .ApplyAllDatabaseChangesOnStartup();

builder.Host.UseWolverine(opts =>
{
    // Under the test runner the entry assembly is the test project, so say where the handlers are
    opts.ApplicationAssembly = typeof(Program).Assembly;

    opts.Policies.AutoApplyTransactions();

    // Every local queue is backed by the durable inbox, so a message, a reply or a scheduled
    // timeout survives a crash just like a workflow tool's history does
    opts.Policies.UseDurableLocalQueues();

    // Two replies for one saga at the same moment (fan-in) lose the optimistic concurrency
    // check on IRevisioned sagas. The loser simply runs again against the fresh saga
    opts.OnException<ConcurrencyException>()
        .RetryWithCooldown(50.Milliseconds(), 100.Milliseconds(), 250.Milliseconds(), 500.Milliseconds());

    // Fan-in. Many replies for one saga at once would mostly lose that concurrency check, over and over. Instead,
    // send the replies through partitioned local queues grouped by saga id: the replies for one saga are handled
    // one at a time, and different sagas still run in parallel
    opts.MessagePartitioning
        .UseInferredMessageGrouping()
        .PublishToPartitionedLocalMessaging("fan-in", 4, topology =>
        {
            topology.Message<SagaWorkflows.FanOutFanIn.FileBackedUp>();
            topology.Message<SagaWorkflows.ChildWorkflows.DeviceProvisioned>();
            topology.Message<SagaWorkflows.ChildWorkflows.DeviceProvisioningFailed>();
            topology.Message<SagaWorkflows.AgentLoop.ToolFinished>();
            topology.Message<SagaWorkflows.HybridAgentLoop.DurableToolFinished>();
            topology.ConfigureQueues(queue => queue.UseDurableInbox());
        });

    // The hybrid agent loop: a model turn is a message on its own queue, so the parallelism cap, retries and rate
    // limits for model calls are ordinary endpoint policy
    opts.PublishMessage<SagaWorkflows.HybridAgentLoop.TakeTurn>().ToLocalQueue("agent-turns").MaximumParallelMessages(5);

    // A failed model call (a 429, say) retries the turn after a pause, not straight away. The Wolverine docs use 1, 5 and
    // 15 seconds; these are shorter only so the tests that fail a model call, or a tool with a 503, stay fast.
    // Registered ahead of the catch-all below, because the first rule that matches an exception wins
    opts.OnException<HttpRequestException>()
        .RetryWithCooldown(100.Milliseconds(), 250.Milliseconds(), 500.Milliseconds());

    // Anything else: try three times in all, then dead letter. A dead lettered step sends its
    // Fault<T> back to a saga that declared a Compensate or Handle(Fault<T>) for it
    opts.OnException<Exception>().RetryTimes(2);

    // The money transfer, the trip and the subscription are here twice: as document sagas, and as event-sourced sagas
    // on the same messages. Workflows:Sagas picks the set this process runs, Document (the default) or EventSourced
    var eventSourced = builder.Configuration["Workflows:Sagas"] == "EventSourced";
    Type[] notRunning = eventSourced
        ? [typeof(SagaWorkflows.MoneyTransfer.Transfer), typeof(SagaWorkflows.TripBooking.Trip), typeof(SagaWorkflows.Subscriptions.Subscription)]
        : [typeof(SagaWorkflows.MoneyTransfer.EventSourcedTransfer), typeof(SagaWorkflows.TripBooking.EventSourcedTrip), typeof(SagaWorkflows.Subscriptions.EventSourcedSubscription)];

    opts.Discovery.CustomizeHandlerDiscovery(q =>
        q.Excludes.WithCondition("The other set of sagas", t => notRunning.Contains(t)));
});

builder.Services.AddWolverineHttp();
builder.Services.AddFakeExternalSystems();
SagaWorkflows.HybridAgentLoop.HybridAgentLoopRegistration.AddHybridAgentLoop(builder.Services);

// The polling saga reads the time through TimeProvider, and so does Wolverine when one is registered: what counts as
// due, and when a delay starts. A test swaps in a clock it can move
builder.Services.AddSingleton(TimeProvider.System);

var app = builder.Build();
app.MapWolverineEndpoints();

return await app.RunJasperFxCommands(args);

public partial class Program;
