using GreeterCodeFirstGrpc.Messages;
using Grpc.Net.Client;
using ProtoBuf.Grpc.Client;

var serverUrl = args.Length > 0 ? args[0] : "http://localhost:5008";
using var channel = GrpcChannel.ForAddress(serverUrl);

// protobuf-net.Grpc builds a typed client straight from the [ServiceContract] interface the server uses.
// No .proto file, no protoc, no generated stubs
var greeter = channel.CreateGrpcService<IGreeterCodeFirstService>();

// Unary
var reply = await greeter.Greet(new GreetRequest { Name = "Erik" });
Console.WriteLine($"Greet       -> {reply.Message}");

// Server streaming
Console.WriteLine("StreamGreetings ->");
await foreach (var item in greeter.StreamGreetings(new StreamGreetingsRequest { Name = "Erik", Count = 5 }))
{
    Console.WriteLine($"  {item.Message}");
}

// Client streaming: hand the proxy an IAsyncEnumerable and get one folded reply back. No stream writer
var summary = await greeter.CollectGreetings(Names());
Console.WriteLine($"CollectGreetings -> {summary.Message} ({summary.Count} greetings)");

static async IAsyncEnumerable<GreetRequest> Names()
{
    foreach (var name in new[] { "Erik", "Ripley", "Newt" })
    {
        yield return new GreetRequest { Name = name };
        await Task.Yield();
    }
}
