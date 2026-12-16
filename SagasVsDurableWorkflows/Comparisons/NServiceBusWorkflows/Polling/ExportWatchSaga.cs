namespace NServiceBusWorkflows.Polling;

// The Wolverine sample's Polling/ExportWatch.cs as an NServiceBus saga: keep asking a slow reporting system whether an
// export is done, waiting longer between tries, until it is done or the deadline passes. The Wolverine version's
// listing of a watch's scheduled messages has no NServiceBus counterpart and is left out of every port.

public record WatchExport(Guid ExportWatchId, string JobId, TimeSpan GiveUpAfter) : ICommand;

// Signals from outside: give the export longer, or stop watching it
public record ExtendExportDeadline(Guid ExportWatchId, TimeSpan By) : ICommand;
public record StopWatchingExport(Guid ExportWatchId) : ICommand;

// Particular's guidance is that a saga doesn't call other systems itself, so the poll is a command to a handler
public record CheckExport(Guid ExportWatchId, string JobId) : ICommand;
public record ExportChecked(Guid ExportWatchId, Uri? Download) : IMessage;

public record ExportReady(Guid ExportWatchId, string JobId, Uri Download, int Polls, DateTimeOffset At) : IEvent;
public record ExportAbandoned(Guid ExportWatchId, string JobId, int Polls, DateTimeOffset At) : IEvent;

public class PollExport;
public class ExportDeadline;

public class ExportWatchData : ContainSagaData
{
    public Guid ExportWatchId { get; set; }
    public string JobId { get; set; } = "";
    public int Polls { get; set; }
    public TimeSpan Wait { get; set; }
    public DateTimeOffset GiveUpAt { get; set; }
}

// Sagas are built by the container, so the clock comes in through the constructor
public class ExportWatchSaga(TimeProvider time) : Saga<ExportWatchData>,
    IAmStartedByMessages<WatchExport>,
    IHandleMessages<ExtendExportDeadline>,
    IHandleMessages<StopWatchingExport>,
    IHandleMessages<ExportChecked>,
    IHandleTimeouts<PollExport>,
    IHandleTimeouts<ExportDeadline>
{
    public static readonly TimeSpan FirstWait = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan LongestWait = TimeSpan.FromMinutes(10);

    protected override void ConfigureHowToFindSaga(SagaPropertyMapper<ExportWatchData> mapper)
        => mapper.MapSaga(saga => saga.ExportWatchId)
            .ToMessage<WatchExport>(message => message.ExportWatchId)
            .ToMessage<ExtendExportDeadline>(message => message.ExportWatchId)
            .ToMessage<StopWatchingExport>(message => message.ExportWatchId);

    public async Task Handle(WatchExport message, IMessageHandlerContext context)
    {
        Data.JobId = message.JobId;
        Data.Wait = FirstWait;
        Data.GiveUpAt = time.GetUtcNow().Add(message.GiveUpAfter);

        await RequestTimeout<PollExport>(context, FirstWait);
        await RequestTimeout<ExportDeadline>(context, message.GiveUpAfter);
    }

    public Task Timeout(PollExport state, IMessageHandlerContext context)
    {
        Data.Polls++;
        return context.Send(new CheckExport(Data.ExportWatchId, Data.JobId));
    }

    public async Task Handle(ExportChecked message, IMessageHandlerContext context)
    {
        if (message.Download is not null)
        {
            // A timeout can't be cancelled. The deadline still fires later, finds no saga and is dropped
            await context.Publish(new ExportReady(Data.ExportWatchId, Data.JobId, message.Download, Data.Polls, time.GetUtcNow()));
            MarkAsComplete();
            return;
        }

        // Back off, up to a ceiling
        Data.Wait = TimeSpan.FromTicks(Math.Min(Data.Wait.Ticks * 2, LongestWait.Ticks));
        await RequestTimeout<PollExport>(context, Data.Wait);
    }

    public async Task Timeout(ExportDeadline state, IMessageHandlerContext context)
    {
        // A timeout can't be moved either: extending the deadline requests a second one, so the first still arrives
        // here. The saga's own GiveUpAt is the deadline that counts
        if (time.GetUtcNow() < Data.GiveUpAt) return;

        await context.Publish(new ExportAbandoned(Data.ExportWatchId, Data.JobId, Data.Polls, time.GetUtcNow()));
        MarkAsComplete();
    }

    public Task Handle(ExtendExportDeadline message, IMessageHandlerContext context)
    {
        Data.GiveUpAt = Data.GiveUpAt.Add(message.By);
        return RequestTimeout<ExportDeadline>(context, Data.GiveUpAt);
    }

    // Completing the saga is the cancel: its outstanding timeouts find no saga when they come due
    public Task Handle(StopWatchingExport message, IMessageHandlerContext context)
    {
        MarkAsComplete();
        return Task.CompletedTask;
    }
}

public class ReportingHandler(IReportingApi api) : IHandleMessages<CheckExport>
{
    public async Task Handle(CheckExport message, IMessageHandlerContext context)
    {
        var status = await api.GetExportStatusAsync(message.JobId, context.CancellationToken);
        await context.Reply(new ExportChecked(message.ExportWatchId, status.Download));
    }
}
