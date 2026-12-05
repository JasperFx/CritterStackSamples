using JasperFx;
using JasperFx.Core;
using JasperFx.Events;
using JasperFx.Events.Projections;
using Marten;
using Messages;
using Npgsql;
using Orders.Credit;
using Orders.PurchaseOrders;
using Wolverine;
using Wolverine.ErrorHandling;
using Wolverine.Http;
using Wolverine.Marten;
using Wolverine.RabbitMQ;

var builder = WebApplication.CreateBuilder(args);

var postgres = builder.Configuration.GetConnectionString("postgres")
               ?? throw new InvalidOperationException("No ConnectionStrings:postgres configured");
var rabbitmq = builder.Configuration.GetConnectionString("rabbitmq")
               ?? throw new InvalidOperationException("No ConnectionStrings:rabbitmq configured");

builder.Services.AddMarten(opts =>
    {
        opts.Connection(postgres);
        opts.DatabaseSchemaName = "orders";

        // Create the order_management database itself if it isn't there yet
        opts.CreateDatabasesForTenants(c =>
            c.MaintenanceDatabase(new NpgsqlConnectionStringBuilder(postgres) { Database = "postgres" }.ConnectionString)
                .ForTenant()
                .CheckAgainstPgDatabase());

        // Order ids come from the client as strings
        opts.Events.StreamIdentity = StreamIdentity.AsString;

        // The purchase order is event sourced, and read back (and decided on) right away
        opts.Projections.Snapshot<PurchaseOrder>(SnapshotLifecycle.Inline);
    })
    // Marten stores the saga, the purchase order and customer credit, and is the inbox and outbox
    .IntegrateWithWolverine()
    .ApplyAllDatabaseChangesOnStartup()
    // A few customers to order for, the first time the application runs
    .InitializeWith<CustomerSeed>();

builder.Host.UseWolverine(opts =>
{
    opts.ServiceName = "Orders";

    opts.Policies.AutoApplyTransactions();

    // Every message in and out goes through Marten's inbox and outbox
    opts.Policies.UseDurableInboxOnAllListeners();
    opts.Policies.UseDurableOutboxOnAllSendingEndpoints();
    opts.Policies.UseDurableLocalQueues();

    // Two orders for one customer at the same moment: the loser of CustomerCredit's optimistic
    // concurrency check simply tries again against the fresh document
    opts.OnException<ConcurrencyException>().RetryWithCooldown(50.Milliseconds(), 100.Milliseconds(), 250.Milliseconds());

    opts.UseRabbitMq(new Uri(rabbitmq))
        .AutoProvision()

        // Integration events go to fanout exchanges, so any service can bind a queue of its own to them.
        // This service consumes its own OrderPlaced to start the order saga
        .DeclareExchange("order-management.orders-placed", exchange =>
        {
            exchange.ExchangeType = ExchangeType.Fanout;
            exchange.BindQueue("order-management.order-saga");
        })
        .DeclareExchange("order-management.order-outcomes", exchange => exchange.ExchangeType = ExchangeType.Fanout);

    // Commands from the retail client
    opts.ListenToRabbitQueue("order-management.orders");

    // OrderPlaced, back from the exchange
    opts.ListenToRabbitQueue("order-management.order-saga");

    opts.PublishMessage<OrderPlaced>().ToRabbitExchange("order-management.orders-placed");
    opts.Publish(x =>
    {
        x.Message<OrderApproved>();
        x.Message<OrderRejected>();
        x.ToRabbitExchange("order-management.order-outcomes");
    });
});

builder.Services.AddWolverineHttp();

var app = builder.Build();

app.MapWolverineEndpoints();

return await app.RunJasperFxCommands(args);

public partial class Program;
