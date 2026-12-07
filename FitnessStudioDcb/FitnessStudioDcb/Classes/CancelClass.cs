using JasperFx.Events;
using JasperFx.Events.Tags;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace FitnessStudioDcb.Classes;

public record CancelClass(Guid ClassId, string Reason);

#region sample_fitness_studio_cancel_class_handler

public static class CancelClassHandler
{
    // The boundary: everything that happened to this class
    public static EventTagQuery Load(CancelClass command)
        => EventTagQuery.For(new ClassId(command.ClassId))
            .AndEventsOfType<ClassScheduled, SpotBooked, ClassCancelled>();

    // IEventBoundary<T> rather than the aggregate alone, to append an event built by hand
    public static void Handle(CancelClass command, [DcbModel] IEventBoundary<ClassRoster> boundary)
    {
        // An unknown class, or one already cancelled: nothing to do
        if (boundary.Aggregate is not { Class: not null, Cancelled: false } roster) return;

        // The explicit way to tag an event. No rule can derive these tags from the event's data: only this
        // decision, which folded the bookings, knows who was booked. Tagged with every booked member, the
        // cancellation lands in each member's own boundary, which frees a spot of their booking allowance, and on
        // each member's MemberActivity document. Its ClassId tag still comes from the [DcbTag] member
        var cancelled = new Event<ClassCancelled>(new ClassCancelled(roster.Class, command.Reason));
        cancelled.WithTag(roster.Booked.Cast<object>().ToArray());

        boundary.AppendOne(cancelled);
    }
}

#endregion

public record CancelClassRequest(string Reason);

public static class CancelClassEndpoint
{
    // Hands the decision to the message handler above, which retries it on a DcbConcurrencyException
    [WolverinePost("/api/classes/{classId}/cancellation")]
    public static (IResult, CancelClass) Post(Guid classId, CancelClassRequest request)
        => (Results.Accepted(), new CancelClass(classId, request.Reason));
}
