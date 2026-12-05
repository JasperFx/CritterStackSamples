using JasperFx.Core;
using Messages;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Wolverine;
using Wolverine.Tracking;

[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace PingPong.Tests;

/// <summary>
/// The Pinger and the Ponger, both started from their own Program in this one process,
/// talking to each other over Wolverine's TCP transport on ports 5580 and 5581
/// </summary>
public class PingPongFixture : IAsyncLifetime
{
    public IHost Pinger { get; private set; } = null!;
    public IHost Ponger { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        Ponger = await ApplicationHost.StartAsync(typeof(Ponger.PingHandler).Assembly);
        Pinger = await ApplicationHost.StartAsync(typeof(Pinger.Worker).Assembly);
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
        // The Pinger's Worker sends a Ping every second. Watch both applications
        // until a Pong comes back to the Pinger
        var session = await fixture.Pinger.TrackActivity()
            .AlsoTrack(fixture.Ponger)
            .IncludeExternalTransports()
            .Timeout(15.Seconds())
            .WaitForMessageToBeReceivedAt<Pong>(fixture.Pinger)
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(_ => Task.CompletedTask));

        // ...and the Pinger's PongHandler handled it
        session.Executed.MessagesOf<Pong>().ShouldNotBeEmpty();
    }

    [Fact]
    public async Task a_ping_sent_from_the_pinger_is_answered_by_the_ponger()
    {
        // Sent through the Pinger's routing rule to port 5581. The tracked session
        // waits until the Pong has come all the way back
        var session = await fixture.Pinger.TrackActivity()
            .AlsoTrack(fixture.Ponger)
            .IncludeExternalTransports()
            .Timeout(15.Seconds())
            .SendMessageAndWaitAsync(new Ping(1000));

        session.Executed.MessagesOf<Ping>().ShouldContain(new Ping(1000));
        session.Received.MessagesOf<Pong>().ShouldContain(new Pong(1000));
    }

    // The handler is a pure function, so it needs no host at all
    [Fact]
    public void the_ping_handler_responds_to_the_sender_with_a_pong_of_the_same_number()
    {
        var response = Ponger.PingHandler.Handle(new Ping(7), NullLogger.Instance);

        response.Message.ShouldBe(new Pong(7));
    }
}
