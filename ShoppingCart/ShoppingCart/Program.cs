using System.Text.Json;
using Dekaf.Consumer;
using JasperFx;
using JasperFx.Events.Daemon;
using JasperFx.Events.Projections;
using Marten;
using Npgsql;
using ShoppingCart.Inventory;
using ShoppingCart.Items;
using ShoppingCart.PriceChange;
using ShoppingCart.Submission;
using Wolverine;
using Wolverine.Http;
using Wolverine.Kafka;
using Wolverine.Marten;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("postgres")
                       ?? throw new InvalidOperationException("No ConnectionStrings:postgres configured");

builder.Services.AddMarten(opts =>
    {
        opts.Connection(connectionString);
        opts.DatabaseSchemaName = "cart";

        // Create the shopping_cart database itself if it isn't there yet
        opts.CreateDatabasesForTenants(c =>
            c.MaintenanceDatabase(new NpgsqlConnectionStringBuilder(connectionString) { Database = "postgres" }.ConnectionString)
                .ForTenant()
                .CheckAgainstPgDatabase());

        // Every stream says which aggregate it belongs to
        opts.Events.UseMandatoryStreamTypeDeclaration = true;

        // Cart Items is the book's live report: folded from the cart's events whenever it is read
        // (Understanding Eventsourcing, p.328 and p.336-337)
        opts.Projections.LiveStreamAggregation<CartItems>();

        // Inventories and Carts with Products are the book's database projections, updated after the events are
        // recorded and so eventually consistent (p.367-373, p.404)
        opts.Projections.Snapshot<Inventories>(SnapshotLifecycle.Async);
        opts.Projections.Snapshot<CartsWithProducts>(SnapshotLifecycle.Async);

        // Submitted Cart Data is written in the transaction that records Cart Submitted, so it is there when the
        // publishing processor is told about the cart
        opts.Projections.Snapshot<SubmittedCartData>(SnapshotLifecycle.Inline);
    })
    .UseLightweightSessions()

    // The events a handler appends are published to Wolverine in the same transaction, through the outbox: that is how
    // the two automations hear about Price Changed and Cart Submitted
    .IntegrateWithWolverine(integration => integration.UseFastEventForwarding = true)

    // The async projections run in this process. The sample runs on one node; several nodes would use HotCold
    .AddAsyncDaemon(DaemonMode.Solo)

    // Build Marten's and Wolverine's tables when the application starts
    .ApplyAllDatabaseChangesOnStartup();

builder.Host.UseWolverine(opts =>
{
    // The Event Model's name: the declared definitions and the specifications join the model by it
    opts.ServiceName = "ShoppingCart";

    opts.Policies.AutoApplyTransactions();

    // The commands the automations issue wait in durable local queues, so a crash loses none of them
    opts.Policies.UseDurableLocalQueues();

    // The book's Kafka records are plain JSON with camel-cased names (p.361-362, p.432-433)
    var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);

    opts.UseKafkaUsingNamedConnection("kafka")
        .AutoProvision()
        .ConfigureConsumers(consumer =>
        {
            consumer.GroupId = "shopping-cart";

            // A report sent before the cart first ran is still read
            consumer.AutoOffsetReset = AutoOffsetReset.Earliest;
        });

    // The inventory system and the pricing system write to their own topics. The durable inbox keeps a message that
    // Kafka delivers twice from being recorded twice
    opts.ListenToKafkaTopic("inventories")
        .ReceiveRawJson<ExternalInventoryChanged>(json)
        .ExternalSystem("Inventory system")
        .UseDurableInbox();

    opts.ListenToKafkaTopic("price_changes")
        .ReceiveRawJson<ExternalPriceChanged>(json)
        .ExternalSystem("Pricing system")
        .UseDurableInbox();

    // The order system reads the whole cart from its topic. The durable outbox sends it only once Cart Published is
    // recorded, which the book does with a Kafka transaction tied to the database transaction (p.435-437)
    opts.PublishMessage<ExternalCartPublished>()
        .ToKafkaTopic("published_carts")
        .PublishRawJson(json)
        .ExternalSystem("Order system")
        .UseDurableOutbox();
});

builder.Services.AddWolverineHttp();

var app = builder.Build();

app.MapWolverineEndpoints();

return await app.RunJasperFxCommands(args);

// Exposed as partial so Alba can bootstrap the host in the specification project
public partial class Program;
