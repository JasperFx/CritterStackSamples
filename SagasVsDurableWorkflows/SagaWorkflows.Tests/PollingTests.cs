using Alba;
using JasperFx.CommandLine;
using JasperFx.Core;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using SagaWorkflows.Polling;
using Wolverine;
using Wolverine.Persistence.Durability.ScheduledMessageManagement;
using Wolverine.Tracking;

namespace SagaWorkflows.Tests;

/// <summary>
/// The application with a clock the tests move. The saga reads the time through the registered TimeProvider, and a
/// tracked session moves a TimeProvider it can advance (FakeTimeProvider here) as it lets time pass, so the saga sees
/// the time each poll and the deadline were due.
/// </summary>
public class ClockedAppFixture : IAsyncLifetime
{
    // Whole seconds, so a time read back from PostgreSQL (microseconds) compares equal to the clock's
    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds()));

    public IAlbaHost Host { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        JasperFxEnvironment.AutoStartHost = true;
        Host = await AlbaHost.For<Program>(x => x.ConfigureServices(services =>
        {
            services.AddSingleton<TimeProvider>(Clock);

            // The tracked session plays each scheduled message when the clock reaches it. The message store's own
            // poller reads the same clock and would run it a second time, so here it doesn't poll during a test
            services.ConfigureWolverine(opts =>
            {
                opts.Durability.ScheduledJobFirstExecution = 1.Hours();
                opts.Durability.ScheduledJobPollingTime = 1.Hours();
            });
        }));

        await Host.CleanAllMartenDataAsync();
    }

    public async ValueTask DisposeAsync() => await Host.DisposeAsync();
}

public class PollingTests(ClockedAppFixture fixture) : IClassFixture<ClockedAppFixture>
{
    private IAlbaHost Host => fixture.Host;
    private FakeReportingApi Api => Host.Services.GetRequiredService<FakeReportingApi>();

    private Task<ITrackedSession> Run(object message)
        => Host.TrackActivity().Timeout(30.Seconds()).SendMessageAndWaitAsync(message);

    private async Task<ExportWatch?> LoadWatch(Guid id)
    {
        await using var session = Host.DocumentStore().QuerySession();
        return await session.LoadAsync<ExportWatch>(id);
    }

    private Task<ScheduledMessageResults> ScheduledFor(ScheduledMessageQuery query)
        => Host.MessageBus().QueryScheduledAsync(query);

    // PlayScheduledMessagesAsync(advanceBy:) plays only the scheduled messages that come due inside the window, in the
    // order they come due, and leaves the rest scheduled. A poll that the window's own polls schedule is played too when
    // it comes due before the window ends. Nothing here waits on a real clock.
    //
    // The polls of this export are due 30 seconds, 1 minute 30 seconds and 3 minutes 30 seconds after the watch starts.
    [Fact]
    public async Task polls_with_a_growing_wait_until_the_export_is_ready()
    {
        var job = $"job-{Guid.NewGuid():N}";
        Api.NotReadyFor[job] = 2;
        var id = Guid.NewGuid();
        var start = fixture.Clock.GetUtcNow();

        var session = await Run(new WatchExport(id, job, GiveUpAfter: 1.Hours()));

        // 29 seconds in, the first poll is not due yet
        session = await session.PlayScheduledMessagesAsync(advanceBy: 29.Seconds());
        (await LoadWatch(id))!.Polls.ShouldBe(0);

        // One more second and it is. The export isn't ready, so the saga waits a minute before it asks again
        session = await session.PlayScheduledMessagesAsync(advanceBy: 1.Seconds());
        var watch = await LoadWatch(id);
        watch!.Polls.ShouldBe(1);
        watch.Wait.ShouldBe(1.Minutes());

        // Thirty seconds later that second poll is still half a minute away
        session = await session.PlayScheduledMessagesAsync(advanceBy: 30.Seconds());
        (await LoadWatch(id))!.Polls.ShouldBe(1);

        // Four more minutes cover the second poll and the third one that it schedules, in that order. The third finds
        // the export ready, at the time it was due, and the watch is over
        session = await session.PlayScheduledMessagesAsync(advanceBy: 4.Minutes());
        var ready = session.Executed.SingleMessage<ExportReady>();
        ready.Download.ToString().ShouldEndWith($"{job}.csv");
        ready.Polls.ShouldBe(3);
        ready.At.ShouldBe(start.Add(3.Minutes()).Add(30.Seconds()));
        (await LoadWatch(id)).ShouldBeNull();

        // The saga cancelled its deadline as it finished, so it isn't left waiting in the inbox table for the hour
        (await ScheduledFor(ExportWatch.TheDeadline(id))).TotalCount.ShouldBe(0);
    }

    // The deadline is scheduled at the start, next to the first poll. Played all at once, it would fire with that poll;
    // with time passing, it fires once its hour is up and not before
    [Fact]
    public async Task gives_up_when_the_deadline_passes()
    {
        var job = $"job-{Guid.NewGuid():N}";
        Api.NotReadyFor[job] = 1000;
        var id = Guid.NewGuid();
        var start = fixture.Clock.GetUtcNow();

        var session = await Run(new WatchExport(id, job, GiveUpAfter: 1.Hours()));

        // Polls at 0:30, 1:30, 3:30, 7:30, 15:30, 25:30, 35:30, 45:30 and 55:30, the wait doubling up to ten minutes
        session = await session.PlayScheduledMessagesAsync(advanceBy: 59.Minutes());
        session.Executed.MessagesOf<ExportAbandoned>().ShouldBeEmpty();
        (await LoadWatch(id))!.Polls.ShouldBe(9);

        // The hour is up. The poll due at 65:30 never runs: the saga is gone by then
        session = await session.PlayScheduledMessagesAsync(advanceBy: 1.Minutes());
        var abandoned = session.Executed.SingleMessage<ExportAbandoned>();
        abandoned.Polls.ShouldBe(9);
        abandoned.At.ShouldBe(start.Add(1.Hours()));
        (await LoadWatch(id)).ShouldBeNull();
    }

    // List what the watch is waiting for, move its deadline, then cancel the lot. The saga does the moving and the
    // cancelling, on its own scheduled messages; the listing is the GET endpoint over IMessageBus.QueryScheduledAsync()
    [Fact]
    public async Task its_scheduled_messages_can_be_listed_moved_and_cancelled()
    {
        var job = $"job-{Guid.NewGuid():N}";
        Api.NotReadyFor[job] = 1000;
        var id = Guid.NewGuid();
        var start = fixture.Clock.GetUtcNow();

        await Run(new WatchExport(id, job, GiveUpAfter: 1.Hours()));

        // The first poll and the deadline, both in the message store and both still changeable
        var scheduled = await Host.GetAsJson<ScheduledStep[]>($"/exports/{id}/scheduled");
        scheduled!.Length.ShouldBe(2);
        scheduled.ShouldAllBe(x => x.Source == nameof(ScheduledMessageSource.Store) && x.CanStillChange);
        scheduled.Single(x => x.MessageType!.Contains(nameof(PollExport))).RunsAt.ShouldBe(start.Add(30.Seconds()));
        scheduled.Single(x => x.MessageType!.Contains(nameof(ExportDeadline))).RunsAt.ShouldBe(start.Add(1.Hours()));

        // Give the export half an hour more. The deadline already scheduled moves; no second one is scheduled
        await Run(new ExtendExportDeadline(id, 30.Minutes()));
        var deadline = (await ScheduledFor(ExportWatch.TheDeadline(id))).Messages.Single();
        deadline.ScheduledTime.ShouldBe(start.Add(90.Minutes()));
        (await LoadWatch(id))!.GiveUpAt.ShouldBe(start.Add(90.Minutes()));

        // Stop watching: the saga completes, and the poll and the deadline it scheduled are cancelled with it
        await Run(new StopWatchingExport(id));
        (await LoadWatch(id)).ShouldBeNull();
        (await Host.GetAsJson<ScheduledStep[]>($"/exports/{id}/scheduled"))!.ShouldBeEmpty();
    }

    // A tracked session plays what it saw scheduled, so it still plays the deadline at its first time, just as a deadline
    // that was already due when it was moved would arrive. The saga checks its own GiveUpAt and ignores it
    [Fact]
    public async Task a_deadline_that_arrives_after_it_was_moved_is_ignored()
    {
        var job = $"job-{Guid.NewGuid():N}";
        Api.NotReadyFor[job] = 1000;
        var id = Guid.NewGuid();

        var session = await Run(new WatchExport(id, job, GiveUpAfter: 1.Hours()));
        await Run(new ExtendExportDeadline(id, 30.Minutes()));

        session = await session.PlayScheduledMessagesAsync(advanceBy: 61.Minutes());
        session.Executed.MessagesOf<ExportDeadline>().ShouldNotBeEmpty();
        session.Executed.MessagesOf<ExportAbandoned>().ShouldBeEmpty();
        (await LoadWatch(id)).ShouldNotBeNull();
    }
}
