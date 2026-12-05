using JasperFx.Core;
using Microsoft.Extensions.Hosting;
using Wolverine;
using Wolverine.Tracking;

[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace PingPongWithRabbitMq.Tests;

/// <summary>
/// The Pinger and the Ponger, both started from their own Program in this one process,
/// talking to each other through RabbitMQ on localhost:5672 (docker compose up -d rabbitmq)
/// </summary>
public class PingPongFixture : IAsyncLifetime
{
    public IHost Pinger { get; private set; } = null!;
    public IHost Ponger { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        // The Ponger declares the "ping-pong-pings" exchange and queue, so it goes first
        Ponger = await ApplicationHost.StartAsync(typeof(Ponger.PingHandler).Assembly);
        Pinger = await ApplicationHost.StartAsync(typeof(Pinger.PingerService).Assembly);
    }

    public async ValueTask DisposeAsync()
    {
        await Pinger.StopAsync();
        await Ponger.StopAsync();
        Pinger.Dispose();
        Ponger.Dispose();
    }
}

public class PingPongTests(PingPongFixture fixture) : IClassFixture<PingPongFixture>
{
    [Fact]
    public async Task the_pinger_gets_a_pong_back_for_its_pings()
    {
        // The PingerService sends a ping every second. Watch both applications
        // until a pong comes back to the Pinger, and the Pinger handles it
        var session = await fixture.Pinger.TrackActivity()
            .AlsoTrack(fixture.Ponger)
            .IncludeExternalTransports()
            .Timeout(15.Seconds())
            .WaitForMessageToBeReceivedAt<Pinger.PongMessage>(fixture.Pinger)
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(_ => Task.CompletedTask));

        session.Executed.MessagesOf<Pinger.PongMessage>().ShouldNotBeEmpty();
    }

    [Fact]
    public async Task a_ping_from_the_pinger_comes_back_as_a_pong_with_the_same_number()
    {
        // Two different .NET types, one message on the wire: the Pinger's PingMessage
        // arrives at the Ponger as the Ponger's own PingMessage
        var session = await fixture.Pinger.TrackActivity()
            .AlsoTrack(fixture.Ponger)
            .IncludeExternalTransports()
            .Timeout(15.Seconds())
            .SendMessageAndWaitAsync(new Pinger.PingMessage(1000));

        session.Executed.MessagesOf<Ponger.PingMessage>().ShouldContain(new Ponger.PingMessage(1000));
        session.Received.MessagesOf<Pinger.PongMessage>().ShouldContain(new Pinger.PongMessage(1000));
    }
}
