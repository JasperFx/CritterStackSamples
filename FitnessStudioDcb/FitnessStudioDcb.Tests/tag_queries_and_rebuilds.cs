using Alba;
using FitnessStudioDcb.Classes;
using FitnessStudioDcb.Members;
using JasperFx.Events;
using JasperFx.Events.Tags;
using Marten;
using Wolverine.Tracking;

namespace FitnessStudioDcb.Tests;

/// <summary>
/// The read side over HTTP with Alba, and a rebuild of the projection grouped by tag. Plain tests: neither is a
/// decision with a Given/When/Then shape.
/// </summary>
[Collection("integration")]
public class tag_queries_and_rebuilds(AppFixture fixture) : IAsyncLifetime
{
    private readonly ClassId theClass = new(Guid.NewGuid());
    private readonly ClassId yoga = new(Guid.NewGuid());
    private readonly MemberId ada = new(Guid.NewGuid());
    private readonly MemberId grace = new(Guid.NewGuid());

    private IAlbaHost Host => fixture.Host;
    private IDocumentStore Store => fixture.Host.DocumentStore();

    public async ValueTask InitializeAsync()
    {
        await Host.ResetAllMartenDataAsync();

        // Every event on a stream of its own, none of them tagged by hand
        await using var session = Store.LightweightSession();
        session.Events.StartStream(theClass.Value, new ClassScheduled(theClass, "Spin", 10));
        session.Events.StartStream(yoga.Value, new ClassScheduled(yoga, "Yoga", 10));
        session.Events.StartStream(ada.Value, new MemberJoined(ada.Value, "Ada", 3));
        session.Events.StartStream(grace.Value, new MemberJoined(grace.Value, "Grace", 3));
        session.Events.StartStream(new SpotBooked(theClass, ada.Value));
        session.Events.StartStream(new SpotBooked(theClass, grace.Value));
        session.Events.StartStream(new SpotBooked(yoga, ada.Value));
        await session.SaveChangesAsync(TestContext.Current.CancellationToken);

        // The cancellation goes through the handler, which tags it with Ada and Grace
        await Host.InvokeMessageAndWaitAsync(new CancelClass(theClass.Value, "Instructor sick"));
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task every_event_comes_back_with_every_tag_it_was_stored_with()
    {
        await using var session = Store.LightweightSession();

        var events = await session.Events.QueryByTagsAsync(EventTagQuery.For(theClass), includeTags: true,
            TestContext.Current.CancellationToken);

        events.Select(x => x.Data.GetType()).ShouldBe([typeof(ClassScheduled), typeof(SpotBooked), typeof(SpotBooked), typeof(ClassCancelled)]);

        // The three ways in: [DcbTag], the typed tag rule, and WithTag()
        tagsOf(events[0]).ShouldBe([theClass], ignoreOrder: true);
        tagsOf(events[1]).ShouldBe([theClass, ada], ignoreOrder: true);
        tagsOf(events[3]).ShouldBe([theClass, ada, grace], ignoreOrder: true);
    }

    private static object[] tagsOf(IEvent e) => e.Tags!.Select(x => x.Value).ToArray();

    [Fact]
    public async Task a_members_timeline_is_a_tag_query_across_every_stream()
    {
        var timeline = await Host.GetAsJson<TimelineEntry[]>($"/api/members/{ada.Value}/timeline");

        timeline!.Select(x => x.EventType).ShouldBe(["member_joined", "spot_booked", "spot_booked", "class_cancelled"]);
    }

    [Fact]
    public async Task a_class_roster_is_folded_from_its_tagged_events()
    {
        var roster = await Host.GetAsJson<ClassRosterView>($"/api/classes/{theClass.Value}/roster");

        roster!.Title.ShouldBe("Spin");
        roster.Cancelled.ShouldBeTrue();
        roster.Booked.Select(x => x.Value).ShouldBe([ada.Value, grace.Value], ignoreOrder: true);
    }

    [Fact]
    public async Task an_unknown_class_has_no_roster()
    {
        await Host.Scenario(x =>
        {
            x.Get.Url($"/api/classes/{Guid.NewGuid()}/roster");
            x.StatusCodeShouldBe(404);
        });
    }

    #region sample_fitness_studio_rebuild_spec

    [Fact]
    public async Task the_projection_grouped_by_tag_rebuilds_from_scratch_to_the_same_documents()
    {
        var before = await activityOf(ada);
        before.ShouldNotBeNull();
        before.ClassesCancelled.ShouldBe(1);
        before.ActiveBookings.ShouldBe(1);

        // The daemon reads each event's stored tags back from the tag tables, and groups the events again
        using var daemon = await Store.BuildProjectionDaemonAsync();
        await daemon.RebuildProjectionAsync<MemberActivityProjection>(TestContext.Current.CancellationToken);

        var after = await activityOf(ada);
        after.ShouldBeEquivalentTo(before);
        (await activityOf(grace))!.ClassesCancelled.ShouldBe(1);
    }

    #endregion

    private async Task<MemberActivity?> activityOf(MemberId member)
    {
        await using var session = Store.QuerySession();
        return await session.LoadAsync<MemberActivity>(member.Value, TestContext.Current.CancellationToken);
    }

    // The roster as it comes over the wire
    public record ClassRosterView(string Title, int Capacity, bool Cancelled, MemberId[] Booked);
}
