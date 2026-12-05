using Grpc.Core;
using Grpc.Net.Client;
using ProgressTrackerWithGrpc.Messages;
using ProtoBuf.Grpc.Client;

var serverUrl = args.Length > 0 ? args[0] : "http://localhost:5009";
using var channel = GrpcChannel.ForAddress(serverUrl);
var tracker = channel.CreateGrpcService<IProgressTrackerService>();

// A full job: every step completes
Console.WriteLine("=== Full job (10 steps) ===");
await foreach (var p in tracker.RunJob(new RunJobRequest { JobName = "build", Steps = 10, StepDelayMs = 100 }))
{
    Console.WriteLine($"  [{p.PercentComplete,3}%] {p.Message}");
}

Console.WriteLine("Job complete.");
Console.WriteLine();

// A cancelled job: the client gives up after step 3, and the server stops working on it
Console.WriteLine("=== Cancelled job (client cancels at step 3) ===");
using var cts = new CancellationTokenSource();
try
{
    await foreach (var p in tracker.RunJob(
                       new RunJobRequest { JobName = "deploy", Steps = 10, StepDelayMs = 100 }, cts.Token))
    {
        Console.WriteLine($"  [{p.PercentComplete,3}%] {p.Message}");
        if (p.Step == 3) await cts.CancelAsync();
    }
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled)
{
    Console.WriteLine("  Job cancelled by client.");
}
