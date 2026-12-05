using EventSourcedSagas.Fulfillment;
using EventSourcedSagas.GiftCards;
using Fisher;
using JasperFx;
using JasperFx.Core;
using JasperFx.Resources;
using Marten;
using Microsoft.Data.SqlClient;
using Npgsql;
using Polecat;
using Wolverine;
using Wolverine.ErrorHandling;
using Wolverine.Fisher;
using Wolverine.Http;
using Wolverine.Marten;
using Wolverine.Polecat;
using Weasel.SqlServer;

var builder = WebApplication.CreateBuilder(args);

// The sagas are the same classes on every Critter Stack event store. EventStore picks the one this process runs on:
// Marten on PostgreSQL (the default), Polecat on SQL Server, or Fisher on a SQLite file
var eventStore = builder.Configuration["EventStore"] ?? "Marten";

switch (eventStore)
{
    case "Marten":
        var postgres = builder.Configuration.GetConnectionString("postgres")
                       ?? throw new InvalidOperationException("No ConnectionStrings:postgres configured");

        builder.Services.AddMarten(opts =>
            {
                opts.Connection(postgres);
                opts.DatabaseSchemaName = "fulfillment";

                // Create the event_sourced_sagas database itself if it isn't there yet
                opts.CreateDatabasesForTenants(c =>
                    c.MaintenanceDatabase(new NpgsqlConnectionStringBuilder(postgres) { Database = "postgres" }.ConnectionString)
                        .ForTenant()
                        .CheckAgainstPgDatabase());
            })
            // Wolverine finds the event-sourced sagas and registers each one as an Inline snapshot of its own stream.
            // Marten is the saga store, and Wolverine's inbox and outbox
            .IntegrateWithWolverine()
            .ApplyAllDatabaseChangesOnStartup();

        // An ancillary store, where the GiftCard saga lives
        builder.Services.AddMartenStore<IGiftCardStore>(opts =>
            {
                opts.Connection(postgres);
                opts.DatabaseSchemaName = "gift_cards";
                opts.CreateDatabasesForTenants(c =>
                    c.MaintenanceDatabase(new NpgsqlConnectionStringBuilder(postgres) { Database = "postgres" }.ConnectionString)
                        .ForTenant()
                        .CheckAgainstPgDatabase());
            })
            .IntegrateWithWolverine()
            .ApplyAllDatabaseChangesOnStartup();
        break;

    case "Polecat":
        var sqlserver = builder.Configuration.GetConnectionString("sqlserver")
                        ?? throw new InvalidOperationException("No ConnectionStrings:sqlserver configured");

        // Create the event_sourced_sagas database itself if it isn't there yet
        await new SqlServerMigrator().EnsureDatabaseExistsAsync(new SqlConnection(sqlserver));

        builder.Services.AddPolecat(opts =>
            {
                opts.ConnectionString = sqlserver;
                opts.DatabaseSchemaName = "fulfillment";
            })
            .ApplyAllDatabaseChangesOnStartup()
            .IntegrateWithWolverine();

        // Build Wolverine's own tables in SQL Server at startup
        builder.Services.AddResourceSetupOnStartup();
        break;

    case "Fisher":
        builder.Services.AddFisher(opts =>
            {
                opts.Connection(builder.Configuration.GetConnectionString("sqlite")
                                ?? throw new InvalidOperationException("No ConnectionStrings:sqlite configured"));
                opts.AutoCreateSchemaObjects = AutoCreate.All;
            })
            .ApplyAllDatabaseChangesOnStartup()
            .IntegrateWithWolverine();
        break;

    default:
        throw new InvalidOperationException($"Unknown EventStore '{eventStore}': use Marten, Polecat or Fisher");
}

builder.Host.UseWolverine(opts =>
{
    opts.ServiceName = "fulfillment";

    opts.Policies.AutoApplyTransactions();

    // Every local queue is backed by the durable inbox, so a saga's timeouts and a failed message's dead letter are
    // kept in the store
    opts.Policies.UseDurableLocalQueues();

    // Completed sagas are kept for 30 days. Then the sweep archives an event-sourced saga's stream
    opts.Policies.RetainCompletedSagas(30.Days());

    // Retried twice, then dead-lettered, or compensated when a Compensate method matches the failure
    opts.OnException<Exception>().RetryTimes(2);

    // The gift card's ancillary store is only there on Marten
    if (eventStore != "Marten")
    {
        opts.Discovery.CustomizeHandlerDiscovery(q =>
            q.Excludes.WithCondition("Kept in an ancillary Marten store", t => t == typeof(GiftCard)));
    }
});

builder.Services.AddSingleton<PaymentLedger>();
builder.Services.AddWolverineHttp();

var app = builder.Build();

// The HTTP endpoints are beside each saga: Fulfillment/FulfillmentEndpoints.cs, Support/SupportTicket.cs, Returns/ReturnRequest.cs
app.MapWolverineEndpoints();

return await app.RunJasperFxCommands(args);

public partial class Program;
