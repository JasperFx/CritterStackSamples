using GreeterProtoFirstGrpc.Messages;
using Grpc.Core;
using Grpc.Net.Client;

var serverUrl = args.Length > 0 ? args[0] : "http://localhost:5003";
using var channel = GrpcChannel.ForAddress(serverUrl);

// Greeter.GreeterClient is generated from greeter.proto in the shared Messages project
var client = new Greeter.GreeterClient(channel);

// Unary
var hello = await client.SayHelloAsync(new HelloRequest { Name = "Erik" });
Console.WriteLine($"SayHello -> {hello.Message}");

var bye = await client.SayGoodbyeAsync(new GoodbyeRequest { Name = "Erik" });
Console.WriteLine($"SayGoodbye -> {bye.Message}");

// Server streaming
Console.WriteLine("StreamGreetings ->");
using (var call = client.StreamGreetings(new StreamGreetingsRequest { Name = "Erik", Count = 5 }))
{
    await foreach (var reply in call.ResponseStream.ReadAllAsync())
    {
        Console.WriteLine($"  {reply.Message}");
    }
}

// Client streaming: write several HelloRequests, then read one folded GreetingSummary
using (var collect = client.CollectGreetings())
{
    foreach (var name in new[] { "Erik", "Ripley", "Newt" })
    {
        await collect.RequestStream.WriteAsync(new HelloRequest { Name = name });
    }

    await collect.RequestStream.CompleteAsync();
    var summary = await collect;
    Console.WriteLine($"CollectGreetings -> {summary.Message} ({summary.Count} greetings)");
}

// Exception mapping: the handler throws KeyNotFoundException, the client sees StatusCode.NotFound
try
{
    await client.FaultAsync(new FaultRequest { Kind = "key" });
}
catch (RpcException ex)
{
    Console.WriteLine($"Fault('key') -> RpcException: {ex.StatusCode} ({ex.Status.Detail})");
}
