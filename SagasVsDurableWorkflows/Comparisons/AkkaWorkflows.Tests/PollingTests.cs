using Akka.Actor;
using AkkaWorkflows.Polling;

namespace AkkaWorkflows.Tests;

// The Wolverine sample's PollingTests, through Akka.NET's TestKit. The TestScheduler fires the timers that are due when
// it's advanced, but the next poll's timer only starts once the actor has handled the answer to the last one, on its own
// thread. So time moves a second at a time, waiting after each second until no poll is in flight
public class PollingTests : WorkflowTestKit
{
    private readonly FakeReportingApi _api = new();
    private readonly IActorRef _watches;
    private readonly DateTimeOffset _start;

    public PollingTests()
    {
        _watches = ExportWatches.Start(Sys, _api);
        _start = Clock.Now;
    }

    private async Task<ExportWatchStatus> settled(Guid id)
    {
        while (true)
        {
            var status = await StateOf<ExportWatchStatus>(_watches, id);
            if (!status.Checking) return status;
        }
    }

    private async Task advance(Guid id, TimeSpan by)
    {
        for (var moved = TimeSpan.Zero; moved < by; moved += TimeSpan.FromSeconds(1))
        {
            Clock.Advance(TimeSpan.FromSeconds(1));
            await settled(id);
        }
    }

    [Fact]
    public async Task polls_with_a_growing_wait_until_the_export_is_ready()
    {
        var job = $"job-{Guid.NewGuid():N}";
        _api.NotReadyFor[job] = 2;
        var id = Guid.NewGuid();
        var outcomes = Outcomes(typeof(ExportReady));

        _watches.Tell(new WatchExport(id, job, TimeSpan.FromHours(1)));
        await settled(id);

        await advance(id, TimeSpan.FromSeconds(29));
        (await settled(id)).Polls.ShouldBe(0);

        await advance(id, TimeSpan.FromSeconds(1));
        var watch = await settled(id);
        watch.Polls.ShouldBe(1);
        watch.Wait.ShouldBe(TimeSpan.FromMinutes(1));

        await advance(id, TimeSpan.FromSeconds(30));
        (await settled(id)).Polls.ShouldBe(1);

        await advance(id, TimeSpan.FromMinutes(4));
        var ready = outcomes.ExpectMsg<ExportReady>();
        ready.Download.ToString().ShouldEndWith($"{job}.csv");
        ready.Polls.ShouldBe(3);
        ready.At.ShouldBe(_start.AddMinutes(3).AddSeconds(30));
        (await settled(id)).Finished.ShouldBeTrue();
    }

    [Fact]
    public async Task gives_up_when_the_deadline_passes()
    {
        var job = $"job-{Guid.NewGuid():N}";
        _api.NotReadyFor[job] = 1000;
        var id = Guid.NewGuid();
        var outcomes = Outcomes(typeof(ExportAbandoned));

        _watches.Tell(new WatchExport(id, job, TimeSpan.FromHours(1)));
        await settled(id);

        await advance(id, TimeSpan.FromMinutes(59));
        outcomes.ExpectNoMsg(TimeSpan.Zero);
        (await settled(id)).Polls.ShouldBe(9);

        await advance(id, TimeSpan.FromMinutes(1));
        var abandoned = outcomes.ExpectMsg<ExportAbandoned>();
        abandoned.Polls.ShouldBe(9);
        abandoned.At.ShouldBe(_start.AddHours(1));
    }

    // Starting the deadline timer again under its key replaces it, so the first deadline never fires: no guard needed
    [Fact]
    public async Task an_extended_deadline_replaces_the_first_one()
    {
        var job = $"job-{Guid.NewGuid():N}";
        _api.NotReadyFor[job] = 1000;
        var id = Guid.NewGuid();
        var outcomes = Outcomes(typeof(ExportAbandoned));

        _watches.Tell(new WatchExport(id, job, TimeSpan.FromHours(1)));
        _watches.Tell(new ExtendExportDeadline(id, TimeSpan.FromMinutes(30)));
        (await settled(id)).GiveUpAt.ShouldBe(_start.AddMinutes(90));

        await advance(id, TimeSpan.FromMinutes(61));
        outcomes.ExpectNoMsg(TimeSpan.Zero);

        await advance(id, TimeSpan.FromMinutes(29));
        outcomes.ExpectMsg<ExportAbandoned>().At.ShouldBe(_start.AddMinutes(90));
    }

    [Fact]
    public async Task stopping_completes_the_watch()
    {
        var id = Guid.NewGuid();
        _watches.Tell(new WatchExport(id, "job", TimeSpan.FromHours(1)));
        _watches.Tell(new StopWatchingExport(id));

        (await settled(id)).Finished.ShouldBeTrue();
    }
}
