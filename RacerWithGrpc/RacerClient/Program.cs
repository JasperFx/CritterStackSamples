#region sample_racer_client_bidirectional_streaming

using System.Runtime.CompilerServices;
using Grpc.Core;
using Grpc.Net.Client;
using ProtoBuf.Grpc.Client;
using RacerContracts;

// Plain HTTP/2 for the local sample. In production, give the server a TLS certificate and use https://
var serverUrl = args.Length > 0 ? args[0] : "http://localhost:5004";

Console.WriteLine($"RacerClient connecting to {serverUrl}");
Console.WriteLine("Starting race. Press Ctrl+C to stop.");

using var channel = GrpcChannel.ForAddress(serverUrl);
var racing = channel.CreateGrpcService<IRacingService>();

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

var racerIds = new[] { "Racer-A", "Racer-B", "Racer-C" };

// Client to server: round-robin speed updates for three racers
async IAsyncEnumerable<RacerUpdate> ProduceUpdates([EnumeratorCancellation] CancellationToken cancellationToken = default)
{
    while (!cancellationToken.IsCancellationRequested)
    {
        foreach (var id in racerIds)
        {
            yield return new RacerUpdate
            {
                RacerId = id,
                Speed = Math.Round(Random.Shared.NextDouble() * 50 + 150, 1) // 150 to 200 km/h
            };

            try
            {
                await Task.Delay(200, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                yield break;
            }
        }
    }
}

// Server to client: the full standings, streamed back after every update. Each snapshot starts at
// position 1, so that's where a new block starts
try
{
    await foreach (var position in racing.RaceAsync(ProduceUpdates(cts.Token), cts.Token))
    {
        if (position.Position == 1)
        {
            Console.WriteLine();
            Console.WriteLine("--- Standings ---");
        }

        Console.WriteLine($"  #{position.Position}  {position.RacerId,-10}  {position.Speed,6:F1} km/h");
    }
}
catch (RpcException e) when (e.StatusCode == StatusCode.Cancelled)
{
    // Ctrl+C
}

Console.WriteLine();
Console.WriteLine("Race finished.");

#endregion
