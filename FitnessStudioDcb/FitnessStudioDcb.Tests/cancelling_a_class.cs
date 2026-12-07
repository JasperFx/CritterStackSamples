using Bobcat;
using Bobcat.Xunit;
using FitnessStudioDcb.Classes;
using JasperFx.Events.Tags;

namespace FitnessStudioDcb.Tests;

[BobcatFeature("Cancelling a class")]
public class cancelling_a_class(AppFixture fixture) : StudioSpec(fixture)
{
    #region sample_fitness_studio_cancel_class_spec

    [BobcatSpec(typeof(CancelClass))]
    public async Task the_cancellation_is_tagged_with_every_booked_member()
    {
        var ada = AnotherMember();
        var grace = AnotherMember();
        await GivenAClass(TheClass);
        await GivenBooked(TheClass, ada);
        await GivenBooked(TheClass, grace);

        await WhenReceived(new CancelClass(TheClass.Value, "Instructor sick"));

        // The class tag from the [DcbTag] member, a member tag per booking from the handler's WithTag()
        ThenEvents(Specify<ClassCancelled>().Tagged(TheClass, ada, grace));

        // So each member's own tag query finds it
        ThenEventsOn(EventTagQuery.For(ada), new ClassCancelled(TheClass, "Instructor sick"));
        ThenEventsOn(EventTagQuery.For(grace), new ClassCancelled(TheClass, "Instructor sick"));
    }

    [BobcatSpec(typeof(CancelClass))]
    public async Task a_booking_that_lands_while_deciding_is_retried_and_tagged_too()
    {
        var ada = AnotherMember();
        var late = AnotherMember();
        await GivenAClass(TheClass);
        await GivenBooked(TheClass, ada);

        // A booking commits between the handler's read and its write. The save fails with a
        // DcbConcurrencyException, the retry policy in Program.cs runs the handler again, and the second
        // decision reads the late booking too
        WhileActing(concurrently: new SpotBooked(TheClass, late.Value));

        await WhenReceived(new CancelClass(TheClass.Value, "Instructor sick"));

        ThenRetried();
        ThenEvents(Specify<ClassCancelled>().Tagged(TheClass, ada, late));
    }

    #endregion

    [BobcatSpec(typeof(CancelClass))]
    public async Task a_class_with_no_bookings_is_tagged_with_the_class_alone()
    {
        await GivenAClass(TheClass);

        await WhenReceived(new CancelClass(TheClass.Value, "Studio flooded"));

        ThenEvents(Specify<ClassCancelled>().Tagged(TheClass));
    }

    [BobcatSpec(typeof(CancelClass))]
    public async Task a_class_already_cancelled_is_left_alone()
    {
        await GivenAClass(TheClass);
        await GivenEvents(TheClass.Value, new ClassCancelled(TheClass, "Instructor sick"));

        await WhenReceived(new CancelClass(TheClass.Value, "Instructor still sick"));

        ThenNoEvents();
    }
}
