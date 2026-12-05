#region sample_pongerbootstrapping
using JasperFx;
using Wolverine;
using Wolverine.Transports.Tcp;

var builder = Host.CreateApplicationBuilder(args);

builder.UseWolverine(opts =>
{
    // Normally inferred. Said out loud here because the tests run the Pinger and
    // the Ponger in one process, and the inferred assembly is shared process-wide
    opts.ApplicationAssembly = typeof(Program).Assembly;

    // Using Wolverine's built in TCP transport
    opts.ListenAtPort(5581);
});

return await builder.Build().RunJasperFxCommands(args);
#endregion
