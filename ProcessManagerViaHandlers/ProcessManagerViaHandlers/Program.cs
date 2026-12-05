using JasperFx;
using JasperFx.Events.Projections;
using Marten;
using Npgsql;
using ProcessManagerViaHandlers.OrderFulfillment;
using Wolverine;
using Wolverine.Http;
using Wolverine.Marten;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("postgres")
                       ?? throw new InvalidOperationException("No ConnectionStrings:postgres configured");

builder.Services.AddMarten(opts =>
    {
        opts.Connection(connectionString);
        opts.DatabaseSchemaName = "process_manager";

        // Create the process_manager_via_handlers database itself if it isn't there yet
        opts.CreateDatabasesForTenants(c =>
            c.MaintenanceDatabase(new NpgsqlConnectionStringBuilder(connectionString) { Database = "postgres" }.ConnectionString)
                .ForTenant()
                .CheckAgainstPgDatabase());

        // Inline snapshot: OrderFulfillmentState is projected on every SaveChangesAsync
        // so that subsequent FetchForWriting calls see the latest state without a daemon.
        opts.Projections.Snapshot<OrderFulfillmentState>(SnapshotLifecycle.Inline);
    })
    .IntegrateWithWolverine()
    .ApplyAllDatabaseChangesOnStartup();

builder.Host.UseWolverine(opts =>
{
    // Wraps handler execution in a Marten session + SaveChangesAsync and wires the outbox.
    opts.Policies.AutoApplyTransactions();

    // Local queues are backed by Marten's inbox, so the scheduled PaymentTimeout and every
    // step of the process survive a restart
    opts.Policies.UseDurableLocalQueues();
});

builder.Services.AddWolverineHttp();

var app = builder.Build();

// The HTTP endpoints are in OrderFulfillment/OrderFulfillmentEndpoints.cs
app.MapWolverineEndpoints();

return await app.RunJasperFxCommands(args);

// Exposed as partial so Alba can bootstrap the host in the test project.
public partial class Program;
