using JasperFx;
using Marten;
using Npgsql;
using Wolverine;
using Wolverine.ErrorHandling;
using Wolverine.Http;
using Wolverine.Marten;
using Wolverine.Transports.Tcp;

namespace SagaFaults.Inventory;

// A class of its own rather than top-level statements: the specifications start both services in one process, and two
// top-level Program classes would both be the global Program
public class Program
{
    public static async Task<int> Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        var connectionString = builder.Configuration.GetConnectionString("postgres")
                               ?? throw new InvalidOperationException("No ConnectionStrings:postgres configured");

        builder.Services.AddMarten(opts =>
            {
                opts.Connection(connectionString);
                opts.DatabaseSchemaName = "inventory";

                // Create the saga_faults database itself if it isn't there yet
                opts.CreateDatabasesForTenants(c =>
                    c.MaintenanceDatabase(new NpgsqlConnectionStringBuilder(connectionString) { Database = "postgres" }.ConnectionString)
                        .ForTenant()
                        .CheckAgainstPgDatabase());
            })
            // Marten is the inventory service's transactional inbox and outbox, and where its dead letters go
            .IntegrateWithWolverine()
            .ApplyAllDatabaseChangesOnStartup();

        var ordersPort = builder.Configuration.GetValue<int>("Ports:Orders");
        var inventoryPort = builder.Configuration.GetValue<int>("Ports:Inventory");

        builder.Host.UseWolverine(opts =>
        {
            opts.ServiceName = "inventory";

            opts.Policies.AutoApplyTransactions();

            // Durable: a dead letter goes to this service's message store, which is where a durable fault is written
            opts.ListenAtPort(inventoryPort).UseDurableInbox();
            opts.Policies.UseDurableOutboxOnAllSendingEndpoints();

            opts.PublishMessage<InventoryReserved>().ToPort(ordersPort);
            opts.PublishMessage<StockChecked>().ToPort(ordersPort);

            // The service's own route for its faults, used only if fault events are switched on
            opts.PublishMessage<Fault<ReserveInventory>>().ToLocalQueue("fault-audit");
            opts.LocalQueue("fault-audit").UseDurableInbox();

            // Every failure is retried twice, so three attempts, then dead-lettered. Fault events stay OFF: no
            // PublishFaultEvents() here, and no routing rule sends a fault back to orders. The orders service asks for
            // the faults it wants
            opts.OnException<Exception>().RetryTimes(2);
        });

        builder.Services.AddWolverineHttp();

        var app = builder.Build();

        // The HTTP endpoints are in Stock/InventoryService.cs
        app.MapWolverineEndpoints();

        return await app.RunJasperFxCommands(args);
    }
}
