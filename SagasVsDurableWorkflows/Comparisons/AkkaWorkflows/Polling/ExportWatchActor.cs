using Akka.Actor;

namespace AkkaWorkflows.Polling;

// The Wolverine sample's Polling/ExportWatch.cs as an Akka.NET persistent actor: keep asking a slow reporting system
// whether an export is done, waiting longer between tries, until it is done or the deadline passes.

public interface IExportWatchMessage
{
    Guid ExportWatchId { get; }
}

public record WatchExport(Guid ExportWatchId, string JobId, TimeSpan GiveUpAfter) : IExportWatchMessage;

public record ExtendExportDeadline(Guid ExportWatchId, TimeSpan By) : IExportWatchMessage;
public record StopWatchingExport(Guid ExportWatchId) : IExportWatchMessage;

public record PollExport(Guid ExportWatchId) : IExportWatchMessage;
public record ExportDeadline(Guid ExportWatchId) : IExportWatchMessage;

// The answer of a poll, piped back to the watch
public record ExportChecked(Guid ExportWatchId, Uri? Download) : IExportWatchMessage;

public record ExportReady(Guid ExportWatchId, string JobId, Uri Download, int Polls, DateTimeOffset At);
public record ExportAbandoned(Guid ExportWatchId, string JobId, int Polls, DateTimeOffset At);

public record ExportWatchStatus(Guid ExportWatchId, int Polls, TimeSpan Wait, DateTimeOffset GiveUpAt, bool Checking, bool Finished);

// Ask the reporting system. Not persisted: it's the activity, run when the poll is new
internal record CheckExport;

public class ExportWatchActor : WorkflowActor
{
    public static readonly TimeSpan FirstWait = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan LongestWait = TimeSpan.FromMinutes(10);

    private readonly Guid _id;
    private readonly IReportingApi _api;

    private string _jobId = "";
    private int _polls;
    private bool _checking;
    private TimeSpan _wait;
    private DateTimeOffset _nextPollAt;
    private DateTimeOffset _giveUpAt;

    public override string PersistenceId => $"export-watch-{_id}";

    public ExportWatchActor(Guid id, IReportingApi api)
    {
        _id = id;
        _api = api;

        Step<WatchExport>((message, at) =>
        {
            _jobId = message.JobId;
            _wait = FirstWait;
            _giveUpAt = at.Add(message.GiveUpAfter);
            return [poll(at), new StartTimer("deadline", new ExportDeadline(_id), message.GiveUpAfter)];
        });

        Step<PollExport>((_, _) =>
        {
            _polls++;
            _checking = true;
            return [new CheckExport()];
        });

        Step<ExportChecked>((result, at) =>
        {
            _checking = false;
            if (result.Download is not null)
            {
                Finished = true;
                return [new Publish(new ExportReady(_id, _jobId, result.Download, _polls, at))];
            }

            _wait = TimeSpan.FromTicks(Math.Min(_wait.Ticks * 2, LongestWait.Ticks));
            return [poll(at)];
        });

        // A timer started again under the same key replaces the old one, so a moved deadline can't fire early
        Step<ExtendExportDeadline>((message, at) =>
        {
            _giveUpAt = _giveUpAt.Add(message.By);
            return [new StartTimer("deadline", new ExportDeadline(_id), _giveUpAt - at)];
        });

        Step<ExportDeadline>((_, at) =>
        {
            Finished = true;
            return [new Publish(new ExportAbandoned(_id, _jobId, _polls, at))];
        });

        Step<StopWatchingExport>((_, _) =>
        {
            Finished = true;
            return [];
        });

        Command<GetState>(_ => Sender.Tell(new ExportWatchStatus(_id, _polls, _wait, _giveUpAt, _checking, Finished)));

        // The call to the reporting system happens outside the journal; its answer comes back as a message
        Command<CheckExport>(_ => _api.GetExportStatusAsync(_jobId, CancellationToken.None)
            .PipeTo(Self, success: status => new ExportChecked(_id, status.Download)));

        RecoveryDone(() =>
        {
            Arm("poll", new PollExport(_id), _nextPollAt);
            Arm("deadline", new ExportDeadline(_id), _giveUpAt);
        });
    }

    public static Props Props(Guid id, IReportingApi api) => Akka.Actor.Props.Create(() => new ExportWatchActor(id, api));

    private StartTimer poll(DateTimeOffset at)
    {
        _nextPollAt = at.Add(_wait);
        return new StartTimer("poll", new PollExport(_id), _wait);
    }
}

public static class ExportWatches
{
    public static IActorRef Start(ActorSystem system, IReportingApi api)
        => WorkflowRegion.Start(system, "export-watches", id => ExportWatchActor.Props(id, api),
            message => message switch
            {
                IExportWatchMessage x => x.ExportWatchId,
                GetState x => x.Id,
                _ => null
            });
}
