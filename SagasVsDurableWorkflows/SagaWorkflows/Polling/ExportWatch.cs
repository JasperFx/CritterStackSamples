using JasperFx;
using JasperFx.Core;
using Wolverine;
using Wolverine.Persistence.Durability.ScheduledMessageManagement;
using Wolverine.Util;

namespace SagaWorkflows.Polling;

// Rebuilt from Temporal's polling samples (samples-dotnet/src/Polling) and Durable Functions' monitor pattern: keep
// asking a slow external system whether a job is done, waiting longer between tries, until it is done or the deadline
// passes.

public record WatchExport(Guid ExportWatchId, string JobId, TimeSpan GiveUpAfter);

// The wait between polls changes, so the delay is on the message rather than the type
public record PollExport(Guid ExportWatchId, TimeSpan Delay) : TimeoutMessage(Delay);

// The overall deadline, scheduled once at the start, next to the first poll
public record ExportDeadline(Guid ExportWatchId, TimeSpan Delay) : TimeoutMessage(Delay);

// Signals from outside: give the export longer, or stop watching it
public record ExtendExportDeadline(Guid ExportWatchId, TimeSpan By);
public record StopWatchingExport(Guid ExportWatchId);

public record ExportReady(Guid ExportWatchId, string JobId, Uri Download, int Polls, DateTimeOffset At);
public record ExportAbandoned(Guid ExportWatchId, string JobId, int Polls, DateTimeOffset At);

public class ExportWatch : Saga, IRevisioned
{
    public static readonly TimeSpan FirstWait = 30.Seconds();
    public static readonly TimeSpan LongestWait = 10.Minutes();

    public Guid Id { get; set; }

    public string JobId { get; set; } = "";
    public int Polls { get; set; }
    public TimeSpan Wait { get; set; }
    public DateTimeOffset GiveUpAt { get; set; }

    // The saga reads the time through TimeProvider rather than DateTimeOffset.UtcNow, so a test can move it
    public static (ExportWatch, PollExport, ExportDeadline) Start(WatchExport command, TimeProvider time)
        => (new ExportWatch
            {
                Id = command.ExportWatchId,
                JobId = command.JobId,
                Wait = FirstWait,
                GiveUpAt = time.GetUtcNow().Add(command.GiveUpAfter)
            },
            new PollExport(command.ExportWatchId, FirstWait),
            new ExportDeadline(command.ExportWatchId, command.GiveUpAfter));

    // The loop body. Asking the external system is the activity, done right here; if the call throws, the usual
    // retries apply to this message
    public async Task<(object, CancelScheduled?)> Handle(PollExport _, IReportingApi api, TimeProvider time,
        CancellationToken cancellation)
    {
        Polls++;
        var status = await api.GetExportStatusAsync(JobId, cancellation);

        if (status.Download is not null)
        {
            MarkCompleted();

            // A deadline left behind would be dropped when it came due, since the saga is gone by then. Cancel it
            // anyway, rather than leave it waiting in the inbox table for hours
            return (new ExportReady(Id, JobId, status.Download, Polls, time.GetUtcNow()), CancelScheduled.Matching(TheDeadline(Id)));
        }

        // Back off, up to a ceiling
        Wait = TimeSpan.FromTicks(Math.Min(Wait.Ticks * 2, LongestWait.Ticks));
        return (new PollExport(Id, Wait), null);
    }

    public ExportAbandoned? Handle(ExportDeadline _, TimeProvider time)
    {
        // A deadline that was already due when it was moved can't be moved any more, and still arrives here. The saga's
        // own GiveUpAt is the deadline that counts
        if (time.GetUtcNow() < GiveUpAt) return null;

        MarkCompleted();
        return new ExportAbandoned(Id, JobId, Polls, time.GetUtcNow());
    }

    // Move the deadline that is already scheduled, rather than schedule a second one
    public RescheduleScheduled Handle(ExtendExportDeadline command)
    {
        GiveUpAt = GiveUpAt.Add(command.By);
        return RescheduleScheduled.Matching(TheDeadline(Id), GiveUpAt);
    }

    // Nothing this saga scheduled should run any more: the next poll and the deadline both go
    public CancelScheduled Handle(StopWatchingExport _)
    {
        MarkCompleted();
        return CancelScheduled.Matching(new ScheduledMessageQuery { SagaId = Id.ToString() });
    }

    // Every message a saga schedules carries the saga's id, so its own scheduled messages are found by that id, and
    // narrowed to one kind by the message type
    public static ScheduledMessageQuery TheDeadline(Guid id) => new()
    {
        SagaId = id.ToString(),
        MessageType = typeof(ExportDeadline).ToMessageTypeName()
    };
}
