using AspireWithRabbitMq;
using AspireWithRabbitMq.Pinger;
using JasperFx;
using Wolverine;
using Wolverine.RabbitMQ;

#region sample_aspire_rabbitmq_pinger_setup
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
        .DeclareExchange("pings", ex =>
        {
            // Declare the exchange and bind the queue so Wolverine creates
            // both at startup through AutoProvision()
            ex.BindQueue("pings");
        });

    // Listen for pong replies coming back from the Ponger service
    opts.ListenToRabbitQueue("pongs");

    // Publish PingMessage to the "pings" exchange
    opts.PublishMessage<PingMessage>().ToRabbitExchange("pings");
});

// Sends a ping every second, so there is always something to look at on the dashboard
builder.Services.AddHostedService<PingerService>();

var app = builder.Build();

// GET /health and GET /alive, which the AppHost polls through WithHttpHealthCheck()
app.MapDefaultEndpoints();

return await app.RunJasperFxCommands(args);
#endregion

public partial class Program;
