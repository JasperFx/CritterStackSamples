# WolverineChat

A very small chat application on Wolverine's SignalR transport. The browser sends a `ChatMessage` through SignalR,
a Wolverine handler turns it into a `ResponseMessage`, and Wolverine sends that back through SignalR to every
connected browser. A background service also pings every browser once a second. This is the code on Wolverine's
[SignalR transport](https://wolverinefx.net/guide/messaging/transports/signalr.html) page.

No Docker needed.

## Packages and versions

| Package | Version |
|---------|---------|
| WolverineFx.SignalR | 7.0.0-rc.5 |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.5 |
| Microsoft.AspNetCore.Mvc.Testing (tests) | 10.0.0 |
| xunit.v3 (tests) | 4.0.4 |

Everything targets `net10.0`, set once in [Directory.Build.props](Directory.Build.props). The browser loads
Microsoft's SignalR JavaScript client (9.0.6) from cdnjs.

## Running it

```bash
cd WolverineChat/WolverineChat
dotnet run
```

and open http://localhost:5154 in two browser windows. Type a user name and a message in one and both windows show
it. The line under the button shows the server's pings arriving.

To use Azure SignalR instead of hosting SignalR in the application, set `ConnectionStrings:azure-signalr`
(for example `export ConnectionStrings__azure-signalr="Endpoint=https://...;AccessKey=...;Version=1.0;"`);
`Program.cs` switches from `UseSignalR()` to `UseAzureSignalR()` when it's there.

`dotnet run -- describe` shows the message type names (`chat_message`, `response_message`, `ping`) the browser code
uses in the `type` field of each message.

## Testing it

From this folder:

```bash
dotnet test --solution WolverineChat.slnx
```

A SignalR client needs a real server, which Alba's `TestServer` isn't, so
[ChatTests.cs](WolverineChat.Tests/ChatTests.cs) starts the application with `WebApplicationFactory.UseKestrel()` on
a free port. A second Wolverine application plays the browser through Wolverine's SignalR client transport
(`UseClientToSignalR()`, `SendViaSignalRClient()`), and a tracked session across both shows a chat message coming
back as a response, and the server's pings arriving. One more test checks the page and script are served, and one
calls the handler, a pure function, directly.

## Walkthrough

1. [Chat.cs](WolverineChat/Chat.cs): the `WolverineChatWebSocketMessage` marker interface (it extends Wolverine's
   `WebSocketMessage`, which gives the types snake_case names on the wire), the three messages, the one-line
   `ChatMessageHandler`, and the `Pinging` background service.
2. [Program.cs](WolverineChat/Program.cs): `UseSignalR()` (or `UseAzureSignalR()`), a publishing rule that sends every
   `WolverineChatWebSocketMessage` to SignalR, and `MapWolverineSignalRHub("/api/messages")`.
3. [wwwroot/chat.js](WolverineChat/wwwroot/chat.js): the browser side. Messages go both ways as JSON strings in a
   slim CloudEvents wrapper, `{ "type": "chat_message", "data": { ... } }`, through the hub's `ReceiveMessage`
   method.

### What changed from the Wolverine sample

- The Razor Pages, Bootstrap, jQuery and the vendored SignalR scripts are gone. The page is one static
  [index.html](WolverineChat/wwwroot/index.html); `sample_using_map_wolverine_signalrhub` now shows
  `UseDefaultFiles()` / `UseStaticFiles()` instead of `MapRazorPages()`.
- The old `Program.cs` called both `UseSignalR()` and `UseAzureSignalR()` with a placeholder connection string. Now
  it picks one, from configuration, so the region still shows both and the application runs as it is.
- `Pinging` uses a primary constructor and a `PeriodicTimer`.

## Where it came from

[`src/Samples/WolverineChat`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/WolverineChat) in
JasperFx/wolverine.
