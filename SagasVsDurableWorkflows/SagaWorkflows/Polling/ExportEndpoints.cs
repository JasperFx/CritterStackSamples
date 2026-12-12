using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.Durability.ScheduledMessageManagement;

namespace SagaWorkflows.Polling;

public record MoreTime(TimeSpan By);

public record ScheduledStep(string? MessageType, DateTimeOffset? RunsAt, string Source, bool CanStillChange);

public static class ExportEndpoints
{
    [WolverinePost("/exports")]
    public static (AcceptResponse, WatchExport) Post(WatchExport command)
        => (new AcceptResponse($"/exports/{command.ExportWatchId}/scheduled"), command);

    // Signals for the running watch. The saga moves or cancels its own scheduled messages
    [WolverinePost("/exports/{exportWatchId}/deadline")]
    public static (AcceptResponse, ExtendExportDeadline) Extend(Guid exportWatchId, MoreTime more)
        => (new AcceptResponse($"/exports/{exportWatchId}/scheduled"), new ExtendExportDeadline(exportWatchId, more.By));

    [WolverinePost("/exports/{exportWatchId}/stop")]
    public static (AcceptResponse, StopWatchingExport) Stop(Guid exportWatchId)
        => (new AcceptResponse($"/exports/{exportWatchId}/scheduled"), new StopWatchingExport(exportWatchId));

    // What the watch is waiting for: its next poll and its deadline, wherever Wolverine is holding them. A workflow
    // engine would show the same thing as the workflow's pending timers
    [WolverineGet("/exports/{id}/scheduled")]
    public static async Task<ScheduledStep[]> Scheduled(Guid id, IMessageBus bus)
    {
        var results = await bus.QueryScheduledAsync(new ScheduledMessageQuery { SagaId = id.ToString() });
        return results.Messages
            .Select(x => new ScheduledStep(x.MessageType, x.ScheduledTime, x.Source.ToString(), x.IsCancellable))
            .ToArray();
    }
}
