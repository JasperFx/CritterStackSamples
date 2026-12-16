using MassTransitWorkflows.Polling;

namespace MassTransitWorkflows.Tests;

// The Wolverine sample's PollingTests, through the MassTransit test harness. With no way to move time, every wait is a
// thousandth of the real one (30 ms first, 600 ms at most, a 3.6 second "hour") and the test waits for it in real time.
// So the tests check what happened, not when: the Wolverine version checks each poll's due time to the second
public class PollingTests : HarnessContext
{
    private static readonly TimeSpan Hour = TimeSpan.FromSeconds(3.6);

    protected override ExportWatchSettings ExportWatchSettings => new()
    {
        FirstWait = TimeSpan.FromMilliseconds(30),
        LongestWait = TimeSpan.FromMilliseconds(600)
    };

    [Fact]
    public async Task polls_with_a_growing_wait_until_the_export_is_ready()
    {
        var job = $"job-{Guid.NewGuid():N}";
        Api.NotReadyFor[job] = 2;
        var id = Guid.NewGuid();

        await Harness.Bus.Publish(new WatchExport(id, job, Hour));

        (await Harness.Published.Any<ExportReady>(x => x.Context.Message.ExportWatchId == id)).ShouldBeTrue();
        var ready = Harness.Published.Select<ExportReady>(x => x.Context.Message.ExportWatchId == id).Single().Context.Message;
        ready.Polls.ShouldBe(3);
        ready.Download.ToString().ShouldEndWith($"{job}.csv");
        (await Saga<ExportWatchStateMachine, ExportWatchState>().NotExists(id)).ShouldBeNull();
    }

    [Fact]
    public async Task gives_up_when_the_deadline_passes()
    {
        var job = $"job-{Guid.NewGuid():N}";
        Api.NotReadyFor[job] = 1000;
        var id = Guid.NewGuid();

        await Harness.Bus.Publish(new WatchExport(id, job, Hour));

        (await Harness.Published.Any<ExportAbandoned>(x => x.Context.Message.ExportWatchId == id)).ShouldBeTrue();

        // Nine polls are due inside the "hour", the last 270 ms before it ends; each wait starts when the previous poll
        // is handled, so on a busy machine the ninth can slip past the deadline
        Harness.Published.Select<ExportAbandoned>(x => x.Context.Message.ExportWatchId == id).Single()
            .Context.Message.Polls.ShouldBeInRange(8, 9);
    }

    // Scheduling the deadline again replaces its token, so MassTransit drops the first one when it arrives: no guard in
    // the saga
    [Fact]
    public async Task an_extended_deadline_replaces_the_first_one()
    {
        var job = $"job-{Guid.NewGuid():N}";
        Api.NotReadyFor[job] = 1000;
        var id = Guid.NewGuid();
        var started = DateTimeOffset.UtcNow;

        await Harness.Bus.Publish(new WatchExport(id, job, TimeSpan.FromSeconds(1)));
        await Harness.Bus.Publish(new ExtendExportDeadline(id, TimeSpan.FromSeconds(1)));

        (await Harness.Published.Any<ExportAbandoned>(x => x.Context.Message.ExportWatchId == id)).ShouldBeTrue();
        var abandoned = Harness.Published.Select<ExportAbandoned>(x => x.Context.Message.ExportWatchId == id).Single().Context.Message;
        (abandoned.At - started).ShouldBeGreaterThanOrEqualTo(TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task stopping_completes_the_watch()
    {
        var id = Guid.NewGuid();
        var watches = Saga<ExportWatchStateMachine, ExportWatchState>();

        await Harness.Bus.Publish(new WatchExport(id, "job", Hour));
        (await watches.Exists(id, x => x.Watching)).ShouldNotBeNull();

        await Harness.Bus.Publish(new StopWatchingExport(id));
        (await watches.NotExists(id)).ShouldBeNull();
    }
}
