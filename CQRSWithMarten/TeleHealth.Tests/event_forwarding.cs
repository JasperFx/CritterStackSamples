using Alba;
using Marten;
using TeleHealth.Boards;
using TeleHealth.Providers;
using TeleHealth.Shifts;
using Wolverine.Http;
using Wolverine.Tracking;

namespace TeleHealth.Tests;

public class event_forwarding(AppFixture fixture) : TeleHealthContext(fixture)
{
    private async Task<Guid> Create(object command, string url)
    {
        var result = await Host.Scenario(x =>
        {
            x.Post.Json(command).ToUrl(url);
            x.StatusCodeShouldBe(201);
        });

        return (await result.ReadAsJsonAsync<CreationResponse<Guid>>())!.Value;
    }

    private async Task<Guid> AShiftInCharting()
    {
        var providerId = await Create(new AddProvider("Larry", "Bird"), "/providers");
        var boardId = await Create(new OpenBoard("Lakers", new DateOnly(2026, 12, 5)), "/boards");
        var shiftId = await Create(new StartProviderShift(boardId, providerId), "/shifts");

        await Host.Scenario(x =>
        {
            x.Post.Json(new StartCharting(1)).ToUrl($"/shifts/{shiftId}/charting/start");
            x.StatusCodeShouldBe(204);
        });

        return shiftId;
    }

    [Fact]
    public async Task starting_a_shift_names_the_provider()
    {
        var providerId = await Create(new AddProvider("Kevin", "McHale"), "/providers");
        var boardId = await Create(new OpenBoard("Celtics", new DateOnly(2026, 12, 5)), "/boards");
        var shiftId = await Create(new StartProviderShift(boardId, providerId), "/shifts");

        var shift = await Host.GetAsJson<ProviderShift>($"/shifts/{shiftId}");
        shift!.Name.ShouldBe("Kevin McHale");
        shift.Status.ShouldBe(ProviderStatus.Ready);
        shift.Version.ShouldBe(1);
    }

    [Fact]
    public async Task finishing_charting_is_forwarded_to_its_handler_and_the_provider_is_ready_again()
    {
        var shiftId = await AShiftInCharting();

        // The tracked session waits for the forwarded event's handler as well as the request
        IScenarioResult result = null!;
        var tracked = await Host.ExecuteAndWaitAsync(async () =>
        {
            result = await Host.Scenario(x =>
            {
                x.Post.Json(new CompleteCharting(2)).ToUrl($"/shifts/{shiftId}/charting/complete");
                x.StatusCodeShouldBe(200);
            });
        });

        (await result.ReadAsJsonAsync<ChartingResponse>())!.Status.ShouldBe(ProviderStatus.Paused);

        // The event went out through the outbox to the durable "charting" local queue...
        var forwarded = tracked.Executed.SingleEnvelope<ChartingFinished>();
        forwarded.Destination.ShouldBe(new Uri("local://charting"));
        forwarded.Message.ShouldBeOfType<ChartingFinished>().ProviderShiftId.ShouldBe(shiftId);

        // ...and its handler appended ProviderReady to the same stream
        await using var session = Host.DocumentStore().LightweightSession();
        var events = await session.Events.FetchStreamAsync(shiftId, token: TestContext.Current.CancellationToken);
        events.Select(x => x.Data.GetType()).ShouldBe(
            [typeof(ProviderJoined), typeof(ChartingStarted), typeof(ChartingFinished), typeof(ProviderReady)]);

        var shift = await Host.GetAsJson<ProviderShift>($"/shifts/{shiftId}");
        shift!.Status.ShouldBe(ProviderStatus.Ready);
        shift.Version.ShouldBe(4);
    }

    [Fact]
    public async Task completing_charting_that_never_started_is_a_400_and_forwards_nothing()
    {
        var providerId = await Create(new AddProvider("Robert", "Parish"), "/providers");
        var boardId = await Create(new OpenBoard("Celtics", new DateOnly(2026, 12, 5)), "/boards");
        var shiftId = await Create(new StartProviderShift(boardId, providerId), "/shifts");

        var tracked = await Host.ExecuteAndWaitAsync(async () =>
        {
            await Host.Scenario(x =>
            {
                x.Post.Json(new CompleteCharting(1)).ToUrl($"/shifts/{shiftId}/charting/complete");
                x.StatusCodeShouldBe(400);
            });
        });

        tracked.Executed.MessagesOf<ChartingFinished>().ShouldBeEmpty();
    }

    [Fact]
    public async Task a_stale_version_is_a_conflict()
    {
        var shiftId = await AShiftInCharting();

        await Host.Scenario(x =>
        {
            // The shift is at version 2 now
            x.Post.Json(new CompleteCharting(1)).ToUrl($"/shifts/{shiftId}/charting/complete");
            x.StatusCodeShouldBe(409);
        });
    }

    [Fact]
    public async Task a_provider_cannot_join_a_closed_board()
    {
        var providerId = await Create(new AddProvider("Danny", "Ainge"), "/providers");
        var boardId = await Create(new OpenBoard("Celtics", new DateOnly(2026, 12, 5)), "/boards");

        await using (var session = Host.DocumentStore().LightweightSession())
        {
            session.Events.Append(boardId, new BoardClosed("Snow day"));
            await session.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await Host.Scenario(x =>
        {
            x.Post.Json(new StartProviderShift(boardId, providerId)).ToUrl("/shifts");
            x.StatusCodeShouldBe(400);
        });
    }

    [Fact]
    public async Task a_provider_cannot_join_a_board_that_does_not_exist()
    {
        var providerId = await Create(new AddProvider("Bill", "Walton"), "/providers");

        await Host.Scenario(x =>
        {
            x.Post.Json(new StartProviderShift(Guid.NewGuid(), providerId)).ToUrl("/shifts");
            x.StatusCodeShouldBe(400);
        });
    }
}
