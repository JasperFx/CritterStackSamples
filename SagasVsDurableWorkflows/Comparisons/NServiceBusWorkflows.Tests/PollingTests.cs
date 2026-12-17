using Microsoft.Extensions.Time.Testing;
using NServiceBus.Testing;
using NServiceBusWorkflows.Polling;

namespace NServiceBusWorkflows.Tests;

// The Wolverine sample's PollingTests. TestableSaga's AdvanceTime moves a FakeTimeProvider, which the saga also reads,
// and fires the timeouts that come due. Each poll is a command to the reporting handler, simulated here, and its reply
// is queued rather than handled; so time moves in small steps, handling the replies between them
public class PollingTests
{
    private readonly FakeReportingApi _api = new();
    private readonly List<TestableSaga<ExportWatchSaga, ExportWatchData>.HandleResult> _results = [];
    private readonly DateTimeOffset _start = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);
    private readonly TestableSaga<ExportWatchSaga, ExportWatchData> _saga;

    public PollingTests()
    {
        _saga = new TestableSaga<ExportWatchSaga, ExportWatchData>(time => new ExportWatchSaga(time), new FakeTimeProvider(_start));
        _saga.SimulateReply<CheckExport, ExportChecked>(x =>
            new ExportChecked(x.ExportWatchId, _api.GetExportStatusAsync(x.JobId, default).Result.Download));
    }

    private async Task<TestableSaga<ExportWatchSaga, ExportWatchData>.HandleResult> handle<T>(T message)
    {
        var result = await _saga.Handle(message);
        _results.Add(result);
        return result;
    }

    private async Task advance(TimeSpan by)
    {
        for (var moved = TimeSpan.Zero; moved < by; moved += TimeSpan.FromSeconds(1))
        {
            _results.AddRange(await _saga.AdvanceTime(TimeSpan.FromSeconds(1)));
            while (_saga.HasQueuedMessages) _results.Add(await _saga.HandleQueuedMessage());
        }
    }

    private T[] published<T>() => _results.SelectMany(x => x.Context.PublishedMessages).Select(x => x.Message).OfType<T>().ToArray();
    private ExportWatchData latest => _results.Last().SagaDataSnapshot;

    [Fact]
    public async Task polls_with_a_growing_wait_until_the_export_is_ready()
    {
        var job = $"job-{Guid.NewGuid():N}";
        _api.NotReadyFor[job] = 2;

        await handle(new WatchExport(Guid.NewGuid(), job, TimeSpan.FromHours(1)));

        await advance(TimeSpan.FromSeconds(29));
        latest.Polls.ShouldBe(0);

        await advance(TimeSpan.FromSeconds(1));
        latest.Polls.ShouldBe(1);
        latest.Wait.ShouldBe(TimeSpan.FromMinutes(1));

        await advance(TimeSpan.FromSeconds(30));
        latest.Polls.ShouldBe(1);

        await advance(TimeSpan.FromMinutes(4));
        var ready = published<ExportReady>().Single();
        ready.Download.ToString().ShouldEndWith($"{job}.csv");
        ready.Polls.ShouldBe(3);
        ready.At.ShouldBe(_start.AddMinutes(3).AddSeconds(30));
        _results.Last(x => x.HandledMessage.Message is ExportChecked).Completed.ShouldBeTrue();
    }

    [Fact]
    public async Task gives_up_when_the_deadline_passes()
    {
        var job = $"job-{Guid.NewGuid():N}";
        _api.NotReadyFor[job] = 1000;

        await handle(new WatchExport(Guid.NewGuid(), job, TimeSpan.FromHours(1)));

        await advance(TimeSpan.FromMinutes(59));
        published<ExportAbandoned>().ShouldBeEmpty();
        latest.Polls.ShouldBe(9);

        await advance(TimeSpan.FromMinutes(1));
        var abandoned = published<ExportAbandoned>().Single();
        abandoned.Polls.ShouldBe(9);
        abandoned.At.ShouldBe(_start.AddHours(1));
    }

    // NServiceBus can't move a timeout, so extending requests a second deadline and the first still arrives. The
    // Wolverine version moves the scheduled deadline instead, and checks the same guard for a deadline already due
    [Fact]
    public async Task a_deadline_that_arrives_after_it_was_extended_is_ignored()
    {
        var job = $"job-{Guid.NewGuid():N}";
        _api.NotReadyFor[job] = 1000;
        var id = Guid.NewGuid();

        await handle(new WatchExport(id, job, TimeSpan.FromHours(1)));
        var extended = await handle(new ExtendExportDeadline(id, TimeSpan.FromMinutes(30)));
        extended.SagaDataSnapshot.GiveUpAt.ShouldBe(_start.AddMinutes(90));

        await advance(TimeSpan.FromMinutes(61));
        _results.ShouldContain(x => x.HandledMessage.Message is ExportDeadline);
        published<ExportAbandoned>().ShouldBeEmpty();

        await advance(TimeSpan.FromMinutes(30));
        published<ExportAbandoned>().Single().At.ShouldBe(_start.AddMinutes(90));
    }

    [Fact]
    public async Task stopping_completes_the_watch()
    {
        var id = Guid.NewGuid();
        await handle(new WatchExport(id, "job", TimeSpan.FromHours(1)));

        (await handle(new StopWatchingExport(id))).Completed.ShouldBeTrue();
    }
}
