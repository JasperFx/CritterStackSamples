using JasperFx;
using Wolverine;
using Wolverine.Kafka;

#region sample_aspire_kafka_consumer_setup
var builder = WebApplication.CreateBuilder(args);

// WolverineFx.ServiceDefaults: OpenTelemetry for the whole Critter Stack, exported to the Aspire
// dashboard, and the default health checks. Then UseWolverine() with this configuration
builder.UseWolverineFromAspire(opts =>
{
    // UseKafkaUsingNamedConnection reads the "kafka" connection string from
    // IConfiguration. .NET Aspire injects it through the WithReference() call in the
    // AppHost after AddKafka("kafka"). The value is the Kafka bootstrap servers address.
    opts.UseKafkaUsingNamedConnection("kafka")
        // AutoProvision directs Wolverine to create any missing Kafka topics at startup.
        // Combined with Aspire's WaitFor(), the Kafka broker is healthy first.
        .AutoProvision();

    // Listen for OrderPlaced messages on the "orders" topic
    opts.ListenToKafkaTopic("orders")
        // The first time this consumer group starts, read the topic from the beginning, so an
        // order published while the consumer was still joining the group is not skipped
        .BeginAtEarliest()
        .ProcessInline();
});

var app = builder.Build();

// GET /health and GET /alive, which the AppHost polls through WithHttpHealthCheck()
app.MapCritterStackDefaultEndpoints();

return await app.RunJasperFxCommands(args);
#endregion

public partial class Program;
