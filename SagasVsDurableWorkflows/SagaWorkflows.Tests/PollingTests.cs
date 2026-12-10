using JasperFx.Core;
using SagaWorkflows.Polling;
using Wolverine.Tracking;

namespace SagaWorkflows.Tests;

public class PollingTests(AppFixture fixture) : WorkflowContext(fixture)
{
    // Wolverine 7 plays a scheduled local message through its queue, so the played poll is itself a
    // Sent record on the new session and SingleMessage<PollExport>() sees two. playInline: true keeps
    // the 6.x behaviour these assertions were written against: the poll runs inline and only the next
    // poll it schedules is Sent.
    private FakeReportingApi Api => Service<FakeReportingApi>();

    [Fact]
    public async Task polls_with_a_growing_wait_until_the_export_is_ready()
    {
        var job = $"job-{Guid.NewGuid():N}";
        Api.NotReadyFor[job] = 2;
        var id = Guid.NewGuid();

        var session = await Run(new WatchExport(id, job, MaxPolls: 10));
        session.Sent.SingleMessage<PollExport>().Delay.ShouldBe(30.Seconds());

        session = await session.PlayScheduledMessagesAsync(30.Seconds(), playInline: true);
        session.Sent.SingleMessage<PollExport>().Delay.ShouldBe(1.Minutes());

        session = await session.PlayScheduledMessagesAsync(30.Seconds(), playInline: true);
        session.Sent.SingleMessage<PollExport>().Delay.ShouldBe(2.Minutes());

        session = await session.PlayScheduledMessagesAsync(30.Seconds(), playInline: true);
        session.Executed.SingleMessage<ExportReady>().Download.ToString().ShouldEndWith($"{job}.csv");
        (await LoadSaga<ExportWatch>(id)).ShouldBeNull();
    }

    [Fact]
    public async Task gives_up_after_the_last_poll()
    {
        var job = $"job-{Guid.NewGuid():N}";
        Api.NotReadyFor[job] = 100;
        var id = Guid.NewGuid();

        var session = await Run(new WatchExport(id, job, MaxPolls: 3));
        for (var i = 0; i < 3; i++)
        {
            session = await session.PlayScheduledMessagesAsync(30.Seconds(), playInline: true);
        }

        session.Executed.SingleMessage<ExportAbandoned>().Polls.ShouldBe(3);
        session.Sent.MessagesOf<PollExport>().ShouldBeEmpty();
    }

    // The two tests above play "whatever is scheduled", one poll per call. This one lets time pass instead.
    // PlayScheduledMessagesAsync(advanceBy:) plays only the scheduled messages that come due inside the window, in the
    // order they come due, and leaves the rest scheduled. A poll that the window's own polls schedule is played too
    // when it comes due before the window ends. Nothing here waits on a real clock.
    //
    // The polls of this export are due 30 seconds, 1 minute 30 seconds and 3 minutes 30 seconds after the watch starts.
    [Fact]
    public async Task time_passes_and_only_the_polls_that_came_due_have_run()
    {
        var job = $"job-{Guid.NewGuid():N}";
        Api.NotReadyFor[job] = 2;
        var id = Guid.NewGuid();

        var session = await Run(new WatchExport(id, job, MaxPolls: 10));

        // 29 seconds in, the first poll is not due yet
        session = await session.PlayScheduledMessagesAsync(advanceBy: 29.Seconds());
        (await LoadSaga<ExportWatch>(id))!.Polls.ShouldBe(0);

        // One more second and it is. The export isn't ready, so the saga waits a minute before it asks again
        session = await session.PlayScheduledMessagesAsync(advanceBy: 1.Seconds());
        var watch = await LoadSaga<ExportWatch>(id);
        watch!.Polls.ShouldBe(1);
        watch.Wait.ShouldBe(1.Minutes());

        // Thirty seconds later that second poll is still half a minute away
        session = await session.PlayScheduledMessagesAsync(advanceBy: 30.Seconds());
        (await LoadSaga<ExportWatch>(id))!.Polls.ShouldBe(1);

        // Four more minutes cover the second poll and the third one that it schedules, in that order.
        // The third finds the export ready, and the watch is over
        session = await session.PlayScheduledMessagesAsync(advanceBy: 4.Minutes());
        session.Executed.SingleMessage<ExportReady>().Download.ToString().ShouldEndWith($"{job}.csv");
        (await LoadSaga<ExportWatch>(id)).ShouldBeNull();
    }
}
