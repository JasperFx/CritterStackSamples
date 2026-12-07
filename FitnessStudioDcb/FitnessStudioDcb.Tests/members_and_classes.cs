using Bobcat;
using Bobcat.Xunit;
using FitnessStudioDcb.Classes;
using FitnessStudioDcb.Members;
using Wolverine.Http;

namespace FitnessStudioDcb.Tests;

[BobcatFeature("Scheduling classes and joining the studio")]
public class scheduling_and_joining(AppFixture fixture) : StudioSpec(fixture)
{
    [BobcatSpec(typeof(ScheduleClass))]
    public async Task a_scheduled_class_is_tagged_by_its_dcb_tag_member()
    {
        var created = await WhenPosted<CreationResponse<Guid>>(new ScheduleClass("Spin", 12));

        ThenResponseIs(201);
        ThenEvents(Specify<ClassScheduled>().With(x => x.Capacity, 12).Tagged(new ClassId(created!.Value)));
    }

    [BobcatSpec(typeof(JoinStudio))]
    public async Task a_new_member_is_tagged_by_the_tag_rule()
    {
        var created = await WhenPosted<CreationResponse<Guid>>(new JoinStudio("Ada", 2));

        ThenResponseIs(201);
        ThenEvents(Specify<MemberJoined>().With(x => x.MaxActiveBookings, 2).Tagged(new MemberId(created!.Value)));
    }
}

[BobcatFeature("A member's activity, projected by tag")]
public class member_activity(AppFixture fixture) : StudioSpec(fixture)
{
    #region sample_fitness_studio_member_activity_spec

    [BobcatSpec(typeof(CancelClass))]
    public async Task a_cancelled_class_reaches_the_activity_of_every_member_booked_into_it()
    {
        var yoga = AnotherClass();
        await GivenAClass(TheClass);
        await GivenAClass(yoga);
        await GivenAMember(TheMember);
        await GivenBooked(TheClass, TheMember);
        await GivenBooked(yoga, TheMember);

        await WhenReceived(new CancelClass(TheClass.Value, "Instructor sick"));

        // Five events on five streams, grouped onto one document by their MemberId tag. The ClassCancelled only
        // carries the member because CancelClassHandler tagged it explicitly
        await ThenReadModel<MemberActivity>(TheMember.Value, Specify<MemberActivity>()
            .With(x => x.Name, "Ada")
            .With(x => x.SpotsBooked, 2)
            .With(x => x.ActiveBookings, 1)
            .With(x => x.ClassesCancelled, 1));
    }

    #endregion
}
