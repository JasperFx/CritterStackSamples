using Bobcat;
using Bobcat.Xunit;
using FitnessStudioDcb.Bookings;
using JasperFx.Events;
using JasperFx.Events.Tags;
using Microsoft.AspNetCore.Mvc;

namespace FitnessStudioDcb.Tests;

[BobcatFeature("Booking a spot")]
public class booking_a_spot(AppFixture fixture) : StudioSpec(fixture)
{
    #region sample_fitness_studio_booking_spec

    [BobcatSpec(typeof(BookSpot))]
    public async Task a_member_books_a_spot_in_a_class()
    {
        await GivenAClass(TheClass);
        await GivenAMember(TheMember);

        await WhenPosted(new BookSpot(TheClass.Value, TheMember.Value));

        ThenResponseIs(204);

        // What the store wrote: the class tag from the [DcbTag] member, the member tag from the typed rule
        ThenEvents(Specify<SpotBooked>().Tagged(TheClass, TheMember));

        // The same event, found by the member's tag alone
        ThenEventsOn(EventTagQuery.For(TheMember), new SpotBooked(TheClass, TheMember.Value));

        // The boundary the endpoint loaded is exactly the one its Load() names
        ThenTheConsistencyBoundaryIs(BookSpotEndpoint.Boundary(TheClass, TheMember));
    }

    #endregion

    #region sample_fitness_studio_boundary_spec

    [BobcatSpec(typeof(BookSpot))]
    public async Task what_would_have_conflicted_with_the_booking()
    {
        await GivenAClass(TheClass);
        await GivenAMember(TheMember);

        await WhenPosted(new BookSpot(TheClass.Value, TheMember.Value));

        // Anyone else booking this class, the class being cancelled, or the member booking any other class
        ThenAConcurrentEventWouldConflict(new SpotBooked(TheClass, AnotherMember().Value));
        ThenAConcurrentEventWouldConflict(new ClassCancelled(TheClass, "Instructor sick"));
        ThenAConcurrentEventWouldConflict(new SpotBooked(AnotherClass(), TheMember.Value));

        // ...but not someone else booking another class
        ThenAConcurrentEventWouldNotConflict(new SpotBooked(AnotherClass(), AnotherMember().Value));
    }

    #endregion

    [BobcatSpec(typeof(BookSpot))]
    public async Task a_full_class_is_refused()
    {
        await GivenAClass(TheClass, capacity: 1);
        await GivenAMember(TheMember);
        await GivenBooked(TheClass, AnotherMember());

        await WhenPosted(new BookSpot(TheClass.Value, TheMember.Value));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, BookSpotEndpoint.ClassFull));
        ThenNoEvents();
    }

    [BobcatSpec(typeof(BookSpot))]
    public async Task a_member_cannot_book_the_same_class_twice()
    {
        await GivenAClass(TheClass);
        await GivenAMember(TheMember);
        await GivenBooked(TheClass, TheMember);

        await WhenPosted(new BookSpot(TheClass.Value, TheMember.Value));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, BookSpotEndpoint.AlreadyBooked));
        ThenNoEvents();
    }

    [BobcatSpec(typeof(BookSpot))]
    public async Task the_booking_limit_counts_every_class_the_member_is_booked_into()
    {
        var yoga = AnotherClass();
        await GivenAClass(yoga);
        await GivenAClass(TheClass);
        await GivenAMember(TheMember, maxActiveBookings: 1);
        await GivenBooked(yoga, TheMember);

        await WhenPosted(new BookSpot(TheClass.Value, TheMember.Value));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, BookSpotEndpoint.LimitReached));
        ThenNoEvents();
    }

    [BobcatSpec(typeof(BookSpot))]
    public async Task a_cancelled_class_gives_the_member_their_booking_back()
    {
        var yoga = AnotherClass();
        await GivenAClass(yoga);
        await GivenAClass(TheClass);
        await GivenAMember(TheMember, maxActiveBookings: 1);
        await GivenBooked(yoga, TheMember);

        // Arranged as CancelClassHandler writes it: tagged explicitly with the member who was booked
        await GivenEvents(yoga.Value, Tagged(new ClassCancelled(yoga, "Instructor sick"), yoga, TheMember));

        await WhenPosted(new BookSpot(TheClass.Value, TheMember.Value));

        ThenResponseIs(204);
        ThenEvents(Specify<SpotBooked>().Tagged(TheClass, TheMember));
    }

    [BobcatSpec(typeof(BookSpot))]
    public async Task a_cancelled_class_is_refused()
    {
        await GivenAClass(TheClass);
        await GivenAMember(TheMember);
        await GivenEvents(TheClass.Value, new ClassCancelled(TheClass, "Instructor sick"));

        await WhenPosted(new BookSpot(TheClass.Value, TheMember.Value));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, BookSpotEndpoint.Cancelled));
        ThenNoEvents();
    }

    [BobcatSpec(typeof(BookSpot))]
    public async Task an_unknown_member_is_refused()
    {
        await GivenAClass(TheClass);

        await WhenPosted(new BookSpot(TheClass.Value, TheMember.Value));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, BookSpotEndpoint.UnknownMember));
        ThenNoEvents();
    }

    #region sample_fitness_studio_concurrent_booking_spec

    [BobcatSpec(typeof(BookSpot))]
    public async Task a_booking_that_lands_inside_the_boundary_while_deciding_is_a_409()
    {
        await GivenAClass(TheClass);
        await GivenAMember(TheMember);

        // Another member books the same class between this decision's read and its write. Tagged with the class by
        // its [DcbTag] member, it is inside the boundary
        WhileActing(concurrently: new SpotBooked(TheClass, AnotherMember().Value));

        await WhenPosted(new BookSpot(TheClass.Value, TheMember.Value));

        ThenResponseIs(409);
        ThenNoEvents();
    }

    #endregion

    [BobcatSpec(typeof(BookSpot))]
    public async Task a_booking_for_another_class_does_not_disturb_the_decision()
    {
        await GivenAClass(TheClass);
        await GivenAMember(TheMember);

        WhileActing(concurrently: new SpotBooked(AnotherClass(), AnotherMember().Value));

        await WhenPosted(new BookSpot(TheClass.Value, TheMember.Value));

        ThenResponseIs(204);
        ThenEvents(Specify<SpotBooked>().Tagged(TheClass, TheMember));
        LastAct.ConcurrentAppendLanded.ShouldBe(true);
    }
}
