using AspireWithPubsub;
using JasperFx;
using Wolverine;
using Wolverine.Http;
using Wolverine.Pubsub;

#region sample_aspire_pubsub_service_setup
var builder = WebApplication.CreateBuilder(args);

// WolverineFx.ServiceDefaults: OpenTelemetry for the whole Critter Stack, exported to the Aspire
// dashboard, and the default health checks. Then UseWolverine() with this configuration
builder.UseWolverineFromAspire(opts =>
{
    // Reads the "pubsub" connection string, which the AppHost's AddPubsubEmulator("pubsub") +
    // WithReference(pubsub) injected as the emulator's endpoint. The project id is the one the
    // AppHost started the emulator with.
    opts.UsePubsubUsingNamedConnection("wolverine", "pubsub")
        .AutoProvision();

    opts.PublishMessage<Ping>().ToPubsubTopic("pings");
    opts.ListenToPubsubTopic("pings");
});
#endregion

builder.Services.AddWolverineHttp();
builder.Services.AddSingleton<PingTally>();

var app = builder.Build();

// GET /health and GET /alive, which the AppHost polls through WithHttpHealthCheck()
app.MapCritterStackDefaultEndpoints();

// POST /pings and GET /pings in Pings.cs
app.MapWolverineEndpoints();

return await app.RunJasperFxCommands(args);

public partial class Program;
