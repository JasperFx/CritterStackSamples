using Alba;
using Marten;
using Wolverine.Bobcat.Http;

namespace FitnessStudioDcb.Tests;

/// <summary>
/// The studio's decisions as Bobcat specifications, on the one host every test shares. Each spec uses classes and
/// members of its own, so nothing one spec appends lands in another's boundary.
/// </summary>
[Collection("integration")]
public abstract class StudioSpec(AppFixture fixture) : WolverineHttpSpec(fixture.Host), IAsyncLifetime
{
    protected readonly ClassId TheClass = new(Guid.NewGuid());
    protected readonly MemberId TheMember = new(Guid.NewGuid());

    protected static ClassId AnotherClass() => new(Guid.NewGuid());
    protected static MemberId AnotherMember() => new(Guid.NewGuid());

    // Arranged through the store, on streams of their own, with no Tagged(...): the store adds the tags the
    // [DcbTag] members and the tag rules imply, exactly as it does for the application's own appends
    protected Task GivenAClass(ClassId @class, int capacity = 10)
        => GivenEvents(@class.Value, new ClassScheduled(@class, "Spin", capacity));

    protected Task GivenAMember(MemberId member, int maxActiveBookings = 3)
        => GivenEvents(member.Value, new MemberJoined(member.Value, "Ada", maxActiveBookings));

    protected Task GivenBooked(ClassId @class, MemberId member)
        => GivenEvents(Guid.NewGuid(), new SpotBooked(@class, member.Value));

    public async ValueTask InitializeAsync() => await fixture.Host.ResetAllMartenDataAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
