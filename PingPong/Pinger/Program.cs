#region sample_bootstrappingpinger
using JasperFx;
using Messages;
using Pinger;
using Wolverine;
using Wolverine.Transports.Tcp;

var builder = Host.CreateApplicationBuilder(args);

builder.UseWolverine(opts =>
{
    // Normally inferred. Said out loud here because the tests run the Pinger and
    // the Ponger in one process, and the inferred assembly is shared process-wide
    opts.ApplicationAssembly = typeof(Program).Assembly;

    // Using Wolverine's built in TCP transport

    // listen to incoming messages at port 5580
    opts.ListenAtPort(5580);

    // route all Ping messages to port 5581
    opts.PublishMessage<Ping>().ToPort(5581);
});

// Sends a new Ping once a second
builder.Services.AddHostedService<Worker>();

// JasperFx's command line: `dotnet run` to run it, `dotnet run -- describe` to see
// Wolverine's routing, handlers and listeners
return await builder.Build().RunJasperFxCommands(args);
#endregion
