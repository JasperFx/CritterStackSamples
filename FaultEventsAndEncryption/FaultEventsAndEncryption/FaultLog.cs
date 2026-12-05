using System.Collections.Concurrent;
using Wolverine.Http;

namespace FaultEventsAndEncryption;

public record FaultRecord(string MessageType, string Identity, string ExceptionType, bool AutoPublished);

// Remembers the faults the fault handlers saw, so you can look at them with GET /faults
public class FaultLog
{
    private readonly ConcurrentQueue<FaultRecord> _faults = new();

    public void Record(FaultRecord fault) => _faults.Enqueue(fault);

    public IReadOnlyList<FaultRecord> All => _faults.ToArray();
}

public static class FaultLogEndpoint
{
    [WolverineGet("/faults")]
    public static IReadOnlyList<FaultRecord> Get(FaultLog log) => log.All;
}
