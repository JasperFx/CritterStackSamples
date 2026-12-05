using Grpc.Net.Client;
using PingPongWithGrpcStreaming.Messages;
using ProtoBuf.Grpc.Client;

var serverUrl = args.Length > 0 ? args[0] : "http://localhost:5002";
using var channel = GrpcChannel.ForAddress(serverUrl);
var pingStreamService = channel.CreateGrpcService<IPingStreamService>();

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

Console.WriteLine("Requesting a stream of 5 pongs every 3 seconds. Ctrl+C to exit.");

for (var round = 0; !cts.IsCancellationRequested; round++)
{
    Console.WriteLine($"-- round {round} --");

    try
    {
        var stream = pingStreamService.PingStream(new PingStreamRequest { Message = $"round-{round}", Count = 5 }, cts.Token);

        await foreach (var reply in stream)
        {
            Console.WriteLine($"  <- {reply.Echo} (handled count: {reply.HandledCount})");
        }

        await Task.Delay(TimeSpan.FromSeconds(3), cts.Token);
    }
    catch (OperationCanceledException)
    {
        break;
    }
    catch (Exception ex)
    {
        // Keep going when the Ponger isn't up yet
        Console.WriteLine($"  !! {ex.GetType().Name}: {ex.Message}");
        await Task.Delay(TimeSpan.FromSeconds(3));
    }
}
