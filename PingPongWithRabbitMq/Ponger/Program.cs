using JasperFx;
using JasperFx.Core;
using Wolverine;
using Wolverine.RabbitMQ;

var builder = Host.CreateApplicationBuilder(args);

builder.UseWolverine(opts =>
{
    // Normally inferred. Said out loud here because the tests run the Pinger and
    // the Ponger in one process, and the inferred assembly is shared process-wide
    opts.ApplicationAssembly = typeof(Program).Assembly;

    // Going to listen to a queue named "ping-pong-pings", but disregard any messages older than
    // 15 seconds
    opts.ListenToRabbitQueue("ping-pong-pings", queue => queue.TimeToLive(15.Seconds()));

    // Configure Rabbit MQ connection to the connection string
    // named "rabbitmq" from IConfiguration. This is *a* way to use
    // Wolverine + Rabbit MQ using Aspire
    opts.UseRabbitMqUsingNamedConnection("rabbitmq")
        .DeclareExchange("ping-pong-pings", exchange =>
        {
            // Also declares the queue too
            exchange.BindQueue("ping-pong-pings");
        })
        .AutoProvision()

        // Option to blow away existing messages in
        // all queues on application startup
        .AutoPurgeOnStartup();
});

return await builder.Build().RunJasperFxCommands(args);
