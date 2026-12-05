using Wolverine.Http;
using Wolverine.Persistence;

namespace OptimizedArtifactWorkflowSample;

public record TrackedMessage(int Number);

public class ReceivedMessage
{
    public Guid Id { get; set; }
    public int Number { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
}

// A message handler: Wolverine generates the code that calls it, and with Marten, the code around it
// that opens a session and commits the transaction
public static class TrackedMessageHandler
{
    public static IStorageAction<ReceivedMessage> Handle(TrackedMessage message, ILogger<TrackedMessage> logger)
    {
        logger.LogInformation("Got message {Number}", message.Number);
        return Storage.Insert(new ReceivedMessage { Number = message.Number, ReceivedAt = DateTimeOffset.UtcNow });
    }
}

// HTTP endpoints, which get generated code of their own
public static class TrackedMessageEndpoints
{
    // Publish a TrackedMessage to the durable "tracked" local queue
    [WolverinePost("/messages/{number}")]
    public static (AcceptResponse, TrackedMessage) Post(int number)
        => (new AcceptResponse("/messages"), new TrackedMessage(number));

    // Every message handled so far
    [WolverineGet("/messages")]
    public static IReadOnlyList<ReceivedMessage> Get([All] IReadOnlyList<ReceivedMessage> messages) => messages;
}
