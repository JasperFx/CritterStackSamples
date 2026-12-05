using System.Net;
using System.Net.Sockets;
using JasperFx.CommandLine;
using JasperFx.Core;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;
using Wolverine;
using Wolverine.SignalR.Client;
using Wolverine.Tracking;

[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace WolverineChat.Tests;

/// <summary>
/// The chat server on a real Kestrel port, plus a second Wolverine application that stands in for
/// a browser by talking to the server through Wolverine's SignalR client transport
/// </summary>
public class ChatFixture : IAsyncLifetime
{
    public int Port { get; } = freePort();
    public Uri HubUri => new($"http://localhost:{Port}/api/messages");

    public WebApplicationFactory<Program> Server { get; private set; } = null!;
    public IHost Browser { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        JasperFxEnvironment.AutoStartHost = true;

        Server = new WebApplicationFactory<Program>();
        Server.UseKestrel(Port);
        Server.StartServer();

        Browser = await Host.CreateDefaultBuilder()
            .UseWolverine(opts =>
            {
                opts.ServiceName = "Browser";
                opts.ApplicationAssembly = typeof(ChatFixture).Assembly;

                // Wolverine's SignalR client transport, connected to the server's
                // WolverineHub at /api/messages just like chat.js is
                opts.UseClientToSignalR(HubUri.ToString());
            }).StartAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await Browser.StopAsync();
        Browser.Dispose();
        await Server.DisposeAsync();
    }

    private static int freePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}

// What the "browser" does with the server's messages: nothing, but Wolverine needs a
// handler to know these message types when they come in
public static class BrowserHandler
{
    public static void Handle(ResponseMessage message) { }
    public static void Handle(Ping ping) { }
}

public class ChatTests(ChatFixture fixture) : IClassFixture<ChatFixture>
{
    [Fact]
    public async Task a_chat_message_comes_back_to_the_browsers_as_a_response()
    {
        var session = await fixture.Browser.TrackActivity()
            .AlsoTrack(fixture.Server.Services)
            .IncludeExternalTransports()
            .Timeout(15.Seconds())
            .WaitForMessageToBeReceivedAt<ResponseMessage>(fixture.Browser)
            .ExecuteAndWaitAsync(c => c.SendViaSignalRClient(fixture.HubUri, new ChatMessage("Hank", "Hey")));

        // The server's ChatMessageHandler handled it...
        session.Executed.MessagesOf<ChatMessage>().ShouldContain(new ChatMessage("Hank", "Hey"));

        // ...and SignalR brought the response back
        session.Received.MessagesOf<ResponseMessage>().ShouldContain(new ResponseMessage("Hank", "Hey"));
    }

    [Fact]
    public async Task the_server_pings_every_connected_browser()
    {
        var session = await fixture.Browser.TrackActivity()
            .AlsoTrack(fixture.Server.Services)
            .IncludeExternalTransports()
            .Timeout(15.Seconds())
            .WaitForMessageToBeReceivedAt<Ping>(fixture.Browser)
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(_ => Task.CompletedTask));

        session.Received.MessagesOf<Ping>().ShouldNotBeEmpty();
    }

    [Fact]
    public async Task the_chat_page_is_served()
    {
        using var client = new HttpClient { BaseAddress = new Uri($"http://localhost:{fixture.Port}") };

        var html = await client.GetStringAsync("/", TestContext.Current.CancellationToken);
        html.ShouldContain("WolverineChat");

        var script = await client.GetStringAsync("/chat.js", TestContext.Current.CancellationToken);
        script.ShouldContain("/api/messages");
    }

    // The handler is a pure function
    [Fact]
    public void a_chat_message_becomes_a_response_message()
    {
        ChatMessageHandler.Handle(new ChatMessage("Hank", "Hey"))
            .ShouldBe(new ResponseMessage("Hank", "Hey"));
    }
}
