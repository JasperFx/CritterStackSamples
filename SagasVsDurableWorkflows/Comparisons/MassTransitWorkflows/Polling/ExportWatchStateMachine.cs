namespace MassTransitWorkflows.Polling;

// The Wolverine sample's Polling/ExportWatch.cs as a MassTransit state machine saga: keep asking a slow reporting
// system whether an export is done, waiting longer between tries, until it is done or the deadline passes.

public record WatchExport(Guid ExportWatchId, string JobId, TimeSpan GiveUpAfter);

public record ExtendExportDeadline(Guid ExportWatchId, TimeSpan By);
public record StopWatchingExport(Guid ExportWatchId);

public record PollExport(Guid ExportWatchId);
public record ExportDeadline(Guid ExportWatchId);

// A saga does its I/O through a consumer, as in the NServiceBus version
public record CheckExport(Guid ExportWatchId, string JobId);
public record ExportChecked(Guid ExportWatchId, Uri? Download);

public record ExportReady(Guid ExportWatchId, string JobId, Uri Download, int Polls, DateTimeOffset At);
public record ExportAbandoned(Guid ExportWatchId, string JobId, int Polls, DateTimeOffset At);

// Settings so a test can shrink the waits
public class ExportWatchSettings
{
    public TimeSpan FirstWait { get; init; } = TimeSpan.FromSeconds(30);
    public TimeSpan LongestWait { get; init; } = TimeSpan.FromMinutes(10);
}

public class ExportWatchState : SagaStateMachineInstance
{
    public Guid CorrelationId { get; set; }
    public string CurrentState { get; set; } = "";
    public string JobId { get; set; } = "";
    public int Polls { get; set; }
    public TimeSpan Wait { get; set; }
    public DateTimeOffset GiveUpAt { get; set; }
    public Guid? PollTokenId { get; set; }
    public Guid? DeadlineTokenId { get; set; }
}

public class ExportWatchStateMachine : MassTransitStateMachine<ExportWatchState>
{
    public State Watching { get; private set; } = null!;

    public Event<WatchExport> Started { get; private set; } = null!;
    public Event<ExportChecked> Checked { get; private set; } = null!;
    public Event<ExtendExportDeadline> Extended { get; private set; } = null!;
    public Event<StopWatchingExport> Stopped { get; private set; } = null!;

    public Schedule<ExportWatchState, PollExport> Poll { get; private set; } = null!;
    public Schedule<ExportWatchState, ExportDeadline> Deadline { get; private set; } = null!;

    public ExportWatchStateMachine(ExportWatchSettings settings, TimeProvider time)
    {
        InstanceState(x => x.CurrentState);

        Event(() => Started, x => x.CorrelateById(context => context.Message.ExportWatchId));
        Event(() => Checked, x => x.CorrelateById(context => context.Message.ExportWatchId));
        Event(() => Extended, x => x.CorrelateById(context => context.Message.ExportWatchId));
        Event(() => Stopped, x => x.CorrelateById(context => context.Message.ExportWatchId));

        Schedule(() => Poll, x => x.PollTokenId, x => x.Received = r => r.CorrelateById(context => context.Message.ExportWatchId));
        Schedule(() => Deadline, x => x.DeadlineTokenId, x => x.Received = r => r.CorrelateById(context => context.Message.ExportWatchId));

        // A poll or a deadline that arrives after the watch is over
        OnUnhandledEvent(context => context.Ignore());

        Initially(
            When(Started)
                .Then(context =>
                {
                    context.Saga.JobId = context.Message.JobId;
                    context.Saga.Wait = settings.FirstWait;
                    context.Saga.GiveUpAt = time.GetUtcNow().Add(context.Message.GiveUpAfter);
                })
                .Schedule(Poll, context => new PollExport(context.Saga.CorrelationId), context => context.Saga.Wait)
                .Schedule(Deadline, context => new ExportDeadline(context.Saga.CorrelationId), context => context.Message.GiveUpAfter)
                .TransitionTo(Watching));

        During(Watching,
            When(Poll.Received)
                .Then(context => context.Saga.Polls++)
                .Publish(context => new CheckExport(context.Saga.CorrelationId, context.Saga.JobId)),
            When(Checked, context => context.Message.Download is not null)
                .Unschedule(Deadline)
                .Publish(context => new ExportReady(context.Saga.CorrelationId, context.Saga.JobId, context.Message.Download!,
                    context.Saga.Polls, time.GetUtcNow()))
                .Finalize(),
            When(Checked, context => context.Message.Download is null)
                .Then(context => context.Saga.Wait = TimeSpan.FromTicks(Math.Min(context.Saga.Wait.Ticks * 2, settings.LongestWait.Ticks)))
                .Schedule(Poll, context => new PollExport(context.Saga.CorrelationId), context => context.Saga.Wait),
            When(Deadline.Received)
                .Publish(context => new ExportAbandoned(context.Saga.CorrelationId, context.Saga.JobId, context.Saga.Polls, time.GetUtcNow()))
                .Finalize(),
            // Scheduling again replaces the token, so the first deadline is ignored if it still arrives
            When(Extended)
                .Then(context => context.Saga.GiveUpAt = context.Saga.GiveUpAt.Add(context.Message.By))
                .Schedule(Deadline, context => new ExportDeadline(context.Saga.CorrelationId),
                    context => context.Saga.GiveUpAt - time.GetUtcNow()),
            When(Stopped)
                .Unschedule(Poll)
                .Unschedule(Deadline)
                .Finalize());

        SetCompletedWhenFinalized();
    }
}

public class ReportingConsumer(IReportingApi api) : IConsumer<CheckExport>
{
    public async Task Consume(ConsumeContext<CheckExport> context)
    {
        var status = await api.GetExportStatusAsync(context.Message.JobId, context.CancellationToken);
        await context.Publish(new ExportChecked(context.Message.ExportWatchId, status.Download));
    }
}
