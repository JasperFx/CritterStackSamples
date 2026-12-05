using AspireWithKafka;
using AspireWithKafka.Publisher;
using JasperFx;
using Wolverine;
using Wolverine.Kafka;

#region sample_aspire_kafka_publisher_setup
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

    // Publish OrderPlaced messages to the "orders" topic
    opts.PublishMessage<OrderPlaced>().ToKafkaTopic("orders");
});

// Publishes an order every second, so there is always something to look at on the dashboard
builder.Services.AddHostedService<PublisherService>();

var app = builder.Build();

// GET /health and GET /alive, which the AppHost polls through WithHttpHealthCheck()
app.MapCritterStackDefaultEndpoints();

return await app.RunJasperFxCommands(args);
#endregion

public partial class Program;
