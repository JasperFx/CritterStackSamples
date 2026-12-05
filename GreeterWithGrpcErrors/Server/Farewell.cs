using GreeterWithGrpcErrors.Messages;

namespace GreeterWithGrpcErrors.Server;

/// <summary>
///     A domain exception: the request breaks a server-side policy. Program.cs maps it to
///     <c>StatusCode.FailedPrecondition</c> with a <c>google.rpc.PreconditionFailure</c> attached.
/// </summary>
public sealed class GreetingForbiddenException(string subject, string reason)
    : Exception($"Greeting forbidden for '{subject}': {reason}")
{
    public string Subject { get; } = subject;
    public string Reason { get; } = reason;
}

public static class FarewellHandler
{
    private static readonly HashSet<string> Banned = new(StringComparer.OrdinalIgnoreCase)
    {
        "voldemort",
        "moriarty"
    };

    // Throws a plain .NET exception, no gRPC vocabulary. The same handler behind an HTTP endpoint would
    // produce a ProblemDetails from the same exception
    public static FarewellReply Handle(FarewellRequest request)
    {
        if (Banned.Contains(request.Name))
        {
            throw new GreetingForbiddenException(request.Name, "name is on the banned list");
        }

        return new FarewellReply { Message = $"Goodbye, {request.Name}" };
    }
}
