using Google.Api.Gax;
using JasperFx;
using Marten;
using Npgsql;
using ServerlessWithOutbox.Orders;
using Wolverine;
using Wolverine.Http;
using Wolverine.Marten;
using Wolverine.Pubsub;
using Wolverine.Pubsub.Http;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("postgres")
                       ?? throw new InvalidOperationException("No ConnectionStrings:postgres configured");

builder.Services.AddMarten(opts =>
    {
        opts.Connection(connectionString);
        opts.DatabaseSchemaName = "orders";

        opts.CreateDatabasesForTenants(c =>
            c.MaintenanceDatabase(new NpgsqlConnectionStringBuilder(connectionString) { Database = "postgres" }.ConnectionString)
                .ForTenant()
                .CheckAgainstPgDatabase());

        // No async daemon in a function. Anything a request reads is a document or an Inline projection
    })
    .IntegrateWithWolverine()
    // A real deployment applies schema as a deploy step (resources setup, db-apply), not on every cold start
    .ApplyAllDatabaseChangesOnStartup();

builder.Host.UseWolverine(opts =>
{
    opts.ServiceName = "serverless-with-outbox";

    #region sample_serverless_with_outbox_mode

    // No background agents, no listeners, no local queues. The outbox still holds: a message is stored with
    // the handler's transaction, sent inline after the commit, and recovered by a durability pass that
    // something outside the process has to trigger
    opts.Durability.Mode = DurabilityMode.ServerlessWithOutbox;

    #endregion

    opts.Policies.AutoApplyTransactions();

    // The emulator when PUBSUB_EMULATOR_HOST is set (launchSettings.json sets it), real Pub/Sub otherwise.
    // No AutoProvision(): it would create "orders" as a pull subscription that nothing reads. The topic and
    // its push subscription are created outside Wolverine, here by setup-emulator.sh
    opts.UsePubsub(builder.Configuration["Pubsub:ProjectId"]!)
        .UseEmulatorDetection(EmulatorDetection.EmulatorOrProduction);

    opts.PublishMessage<OrderPlaced>().ToPubsubTopic("orders");

    // Declared, never polled. It tells the push receiver how to read what the "orders" subscription pushes
    opts.ListenToPubsubTopic("orders");
});

builder.Services.AddWolverineHttp();

var app = builder.Build();

app.MapWolverineEndpoints();

#region sample_serverless_routes

// POST /_wolverine/durability/pass: what Cloud Scheduler, EventBridge or a timer calls. Both routes send
// messages and change data, so mapping either one throws unless it makes an authorization decision.
// AllowAnonymous is right only when something in front of the application already decided who may call it
// (Cloud Run IAM, an API gateway authorizer, a function key). Locally, nothing does
app.MapWolverineDurabilityEndpoints(opts => opts.AllowAnonymous());

// Every push subscription posts here. Each message is read by the Pub/Sub endpoint whose subscription the
// push request names, and a redelivery is recognized through the durable inbox
app.MapPubsubPushReceiver("/pubsub/push", opts => opts.AllowAnonymous());

#endregion

return await app.RunJasperFxCommands(args);

public partial class Program;
