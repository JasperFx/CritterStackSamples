using Wolverine;

namespace FaultEventsAndEncryption;

public record OrderPlaced(Guid Id, string Sku);

// Always throws. The MoveToErrorQueue() rule for InvalidOperationException in Program.cs
// makes that terminal on the first attempt, and the move to the dead letter queue
// publishes a Fault<OrderPlaced>
public static class OrderPlacedHandler
{
    public static void Handle(OrderPlaced message) =>
        throw new InvalidOperationException($"could not place order {message.Id} for {message.Sku}");
}

// Subscribes to Fault<OrderPlaced>, like a support dashboard or a compensating
// process would. Fault<T> carries the original message, the exception and the attempts
public static class OrderPlacedFaultHandler
{
    public static void Handle(Fault<OrderPlaced> fault, Envelope envelope, FaultLog log, ILogger logger)
    {
        // Only faults that Wolverine published itself carry this header. A Fault<T> that
        // somebody published by hand doesn't
        var auto = envelope.Headers.TryGetValue(FaultHeaders.AutoPublished, out var value) && value == "true";

        logger.LogWarning("Fault captured for order {OrderId} ({How}): {ExceptionType} - {Message} (attempt {Attempts})",
            fault.Message.Id, auto ? "auto" : "manual", fault.Exception.Type, fault.Exception.Message, fault.Attempts);

        log.Record(new FaultRecord(nameof(OrderPlaced), fault.Message.Id.ToString(), fault.Exception.Type, auto));
    }
}

// Also always throws, but Program.cs opts it out of fault events with DoNotPublishFault().
// The failure goes to the dead letter queue silently
public record HighVolumeChatter(int Tick);

public static class HighVolumeChatterHandler
{
    public static void Handle(HighVolumeChatter message) =>
        throw new InvalidOperationException($"chatter tick {message.Tick} is noise");
}
