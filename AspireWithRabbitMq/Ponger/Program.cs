using AspireWithRabbitMq;
using JasperFx;
using Wolverine;
using Wolverine.RabbitMQ;

#region sample_aspire_rabbitmq_ponger_setup
var builder = WebApplication.CreateBuilder(args);

// This sample's own service defaults (ServiceDefaults/Extensions.cs): OpenTelemetry for Wolverine's
// "Wolverine" ActivitySource and Meter, exported to the Aspire dashboard, plus the default health checks
builder.AddServiceDefaults();

builder.UseWolverine(opts =>
{
    // UseRabbitMqUsingNamedConnection reads the "rabbitmq" connection string from
    // IConfiguration. .NET Aspire injects it through the WithReference() call in the
    // AppHost after AddRabbitMQ("rabbitmq").
    opts.UseRabbitMqUsingNamedConnection("rabbitmq")
        // AutoProvision directs Wolverine to create any missing exchanges, queues,
        // or bindings at startup. Combined with Aspire's WaitFor(), the RabbitMQ
        // broker is healthy before this runs.
        .AutoProvision()
        .DeclareExchange("pings", ex => ex.BindQueue("pings"))
        .DeclareQueue("pongs");

    // Listen for incoming ping messages
    opts.ListenToRabbitQueue("pings");

    // Send pong replies back through the pongs queue
    opts.PublishMessage<PongMessage>().ToRabbitQueue("pongs");
});

var app = builder.Build();

// GET /health and GET /alive, which the AppHost polls through WithHttpHealthCheck()
app.MapDefaultEndpoints();

return await app.RunJasperFxCommands(args);
#endregion

public partial class Program;
