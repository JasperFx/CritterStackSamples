using System.Text.Json.Serialization;
using IncidentService;
using JasperFx;
using JasperFx.Events.Daemon;
using JasperFx.Events.Projections;
using Marten;
using Npgsql;
using Wolverine;
using Wolverine.Http;
using Wolverine.Marten;
using Wolverine.RabbitMQ;

var builder = WebApplication.CreateBuilder(args);

// ConnectionStrings:incidents. appsettings.json has the docker-compose database, and under
// .NET Aspire the AppHost replaces it with the database it started
var connectionString = builder.Configuration.GetConnectionString("incidents")
                       ?? throw new InvalidOperationException("No ConnectionStrings:incidents configured");

#region sample_incident_service_marten

builder.Services.AddMarten(opts =>
    {
        opts.Connection(connectionString);
        // A test host can ask for a schema of its own, so that several hosts can share one database
        opts.DatabaseSchemaName = builder.Configuration["Marten:Schema"] ?? "incidents";

        // Create the incident_service database itself if it isn't there yet
        opts.CreateDatabasesForTenants(c =>
            c.MaintenanceDatabase(new NpgsqlConnectionStringBuilder(connectionString) { Database = "postgres" }.ConnectionString)
                .ForTenant()
                .CheckAgainstPgDatabase());

        // Keep the Incident document up to date in the same transaction that appends its events,
        // so a read straight out of the database is always consistent with the stream
        opts.Projections.Snapshot<Incident>(SnapshotLifecycle.Inline);

        // The list of incidents is only read, so it can lag a moment behind. Marten's
        // async daemon builds it in the background
        opts.Projections.Snapshot<IncidentSummary>(SnapshotLifecycle.Async);

        // An archived incident stream moves to its own PostgreSQL partition
        opts.Events.UseArchivedStreamPartitioning = true;

        // An optimization you'd want with FetchForWriting(), which the aggregate handler workflow uses
        opts.Projections.UseIdentityMapForAggregates = true;
    })

    // Another performance optimization if you're starting from scratch
    .UseLightweightSessions()

    // This adds configuration with Wolverine's transactional outbox and
    // Marten middleware support to Wolverine
    .IntegrateWithWolverine()

    // Run the async projections in this process, on one node of the cluster at a time
    .AddAsyncDaemon(DaemonMode.HotCold)

    // Build Marten's and Wolverine's tables when the application starts
    .ApplyAllDatabaseChangesOnStartup();

#endregion

builder.Services.AddSingleton<IEmailGateway, LoggingEmailGateway>();

#region sample_incident_service_wolverine

// WolverineFx.ServiceDefaults: OpenTelemetry for the whole Critter Stack, exported to the
// Aspire dashboard when there is one, and the default health checks. Then UseWolverine()
builder.UseWolverineFromAspire(opts =>
{
    // This is almost an automatic default to have
    // Wolverine apply transactional middleware to any
    // endpoint or handler that uses persistence services
    opts.Policies.AutoApplyTransactions();

    // ConnectionStrings:rabbitmq, by name. Wolverine reads the value when it starts
    opts.UseRabbitMqUsingNamedConnection("rabbitmq")
        // Create the queue if it isn't there
        .AutoProvision();

    // Problems the customer portal reports
    opts.ListenToRabbitQueue("problems");
});

#endregion

// To add Wolverine.HTTP services to the IoC container
builder.Services.AddWolverineHttp();

// Wolverine.HTTP uses ASP.NET Core's JSON options. Enums as names, so a client
// can send "Email" and "Database"
builder.Services.ConfigureHttpJsonOptions(x => x.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.MapWolverineEndpoints();

// GET /health and GET /alive, which the AppHost polls through WithHttpHealthCheck()
app.MapCritterStackDefaultEndpoints();

// Using the expanded command line options for the Critter Stack
// that are helpful for code generation, database migrations, and diagnostics
return await app.RunJasperFxCommands(args);

#region sample_program_marker
// Adding this just makes it easier to bootstrap your
// application in a test harness project. Only a convenience
public partial class Program;

#endregion
