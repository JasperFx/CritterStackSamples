using Grpc.Net.Client;
using PingPongWithGrpc.Messages;
using ProtoBuf.Grpc.Client;

var serverUrl = args.Length > 0 ? args[0] : "http://localhost:5001";
using var channel = GrpcChannel.ForAddress(serverUrl);

// protobuf-net.Grpc builds the client from the [ServiceContract] interface. No generated stubs
var pingService = channel.CreateGrpcService<IPingService>();

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

Console.WriteLine("Pinging the Ponger every second. Ctrl+C to exit.");

for (var i = 0; !cts.IsCancellationRequested; i++)
{
    try
    {
        var reply = await pingService.Ping(new PingRequest { Message = $"ping {i}" }, cts.Token);
        Console.WriteLine($"  <- {reply.Echo} (handled count: {reply.HandledCount})");
        await Task.Delay(TimeSpan.FromSeconds(1), cts.Token);
    }
    catch (OperationCanceledException)
    {
        break;
    }
    catch (Exception ex)
    {
        // Keep going when the Ponger isn't up yet
        Console.WriteLine($"  !! {ex.GetType().Name}: {ex.Message}");
        await Task.Delay(TimeSpan.FromSeconds(1));
    }
}
