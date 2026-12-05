using Google.Rpc;
using GreeterWithGrpcErrors.Messages;
using Grpc.Core;
using Grpc.Net.Client;
using ProtoBuf.Grpc.Client;

var serverUrl = args.Length > 0 ? args[0] : "http://localhost:5005";
using var channel = GrpcChannel.ForAddress(serverUrl);
var greeter = channel.CreateGrpcService<IGreeterService>();

Console.WriteLine("=== Valid call ===");
var ok = await greeter.Greet(new GreetRequest { Name = "Erik", Age = 30 });
Console.WriteLine($"  -> {ok.Message}");

Console.WriteLine();
Console.WriteLine("=== Validation failure (BadRequest) ===");
try
{
    await greeter.Greet(new GreetRequest { Name = "", Age = -1 });
}
catch (RpcException ex)
{
    PrintRichError(ex);
}

Console.WriteLine();
Console.WriteLine("=== Domain exception (PreconditionFailure) ===");
try
{
    await greeter.Farewell(new FarewellRequest { Name = "voldemort" });
}
catch (RpcException ex)
{
    PrintRichError(ex);
}

static void PrintRichError(RpcException ex)
{
    Console.WriteLine($"  gRPC status : {ex.StatusCode}");

    // GetRpcStatus() reads the google.rpc.Status out of the grpc-status-details-bin trailer, or returns
    // null when the server didn't attach one
    var richStatus = ex.GetRpcStatus();
    if (richStatus is null)
    {
        Console.WriteLine("  (no rich details attached)");
        return;
    }

    Console.WriteLine($"  rich code   : {(Code)richStatus.Code}");

    // Each detail is a packed Any. Unpacking them is the gRPC equivalent of reading the fields of a
    // ValidationProblemDetails or ProblemDetails over HTTP
    foreach (var detail in richStatus.Details)
    {
        if (detail.Is(BadRequest.Descriptor))
        {
            Console.WriteLine("  BadRequest:");
            foreach (var violation in detail.Unpack<BadRequest>().FieldViolations)
            {
                Console.WriteLine($"    - {violation.Field}: {violation.Description}");
            }
        }
        else if (detail.Is(PreconditionFailure.Descriptor))
        {
            Console.WriteLine("  PreconditionFailure:");
            foreach (var violation in detail.Unpack<PreconditionFailure>().Violations)
            {
                Console.WriteLine($"    - [{violation.Type}] {violation.Subject}: {violation.Description}");
            }
        }
        else
        {
            Console.WriteLine($"  (unhandled detail type: {detail.TypeUrl})");
        }
    }
}
