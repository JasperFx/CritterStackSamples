using JasperFx.Events.Aggregation;
using JasperFx.Events.Tags;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace FitnessStudioDcb.Bookings;

public record BookSpot(Guid ClassId, Guid MemberId);

#region sample_fitness_studio_booking_decision

/// <summary>
/// The state one booking decides on, which no single stream holds: the class's capacity and bookings, and the
/// member's membership and every class they are booked into. Folded from the events tagged with the class OR
/// the member.
/// </summary>
[BoundaryAggregate]
public partial class BookingDecision
{
    public ClassId? Class { get; private set; }
    public int Capacity { get; private set; }
    public bool ClassCancelled { get; private set; }
    public HashSet<Guid> BookedIntoClass { get; } = [];

    public MemberId? Member { get; private set; }
    public int MaxActiveBookings { get; private set; }
    public HashSet<ClassId> MembersActiveClasses { get; } = [];

    // Only the class's condition reads ClassScheduled, and only the member's reads MemberJoined, so they say
    // which class and which member this decision is about
    public void Apply(ClassScheduled e)
    {
        Class = e.Class;
        Capacity = e.Capacity;
    }

    public void Apply(MemberJoined e)
    {
        Member = new MemberId(e.Member);
        MaxActiveBookings = e.MaxActiveBookings;
    }

    // Both conditions read SpotBooked: the class's bookings, and the member's bookings in any class. An event
    // that both select is folded once
    public void Apply(SpotBooked e)
    {
        if (e.Class == Class) BookedIntoClass.Add(e.Member);
        if (e.Member == Member?.Value) MembersActiveClasses.Add(e.Class);
    }

    // This class cancelled, or another class the member was booked into: CancelClassHandler tagged that
    // cancellation with the member, so the member's condition reads it and the booking no longer counts
    public void Apply(ClassCancelled e)
    {
        if (e.Class == Class) ClassCancelled = true;
        MembersActiveClasses.Remove(e.Class);
    }
}

#endregion

#region sample_fitness_studio_book_spot_endpoint

public static class BookSpotEndpoint
{
    public const string UnknownClass = "There is no such class";
    public const string UnknownMember = "There is no such member";
    public const string Cancelled = "The class was cancelled";
    public const string AlreadyBooked = "The member is already booked into this class";
    public const string ClassFull = "The class is full";
    public const string LimitReached = "The member has reached their booking limit";

    // The consistency boundary: the events this decision reads. Another booking, or a cancellation, appended
    // inside it between this decision's read and its write fails the write with a DcbConcurrencyException
    public static EventTagQuery Load(BookSpot command)
        => Boundary(new ClassId(command.ClassId), new MemberId(command.MemberId));

    public static EventTagQuery Boundary(ClassId @class, MemberId member)
        => EventTagQuery.For(@class).AndEventsOfType<ClassScheduled, SpotBooked, ClassCancelled>()
            .Or(member).AndEventsOfType<MemberJoined, SpotBooked, ClassCancelled>();

    // The sad path, decided over the same boundary. Null when no event matched the query at all
    public static ProblemDetails Validate(BookingDecision? decision)
    {
        var refusal = decision switch
        {
            null or { Class: null } => UnknownClass,
            { Member: null } => UnknownMember,
            { ClassCancelled: true } => Cancelled,
            _ when decision.BookedIntoClass.Contains(decision.Member.Value) => AlreadyBooked,
            _ when decision.BookedIntoClass.Count >= decision.Capacity => ClassFull,
            _ when decision.MembersActiveClasses.Count >= decision.MaxActiveBookings => LimitReached,
            _ => null
        };

        return refusal is null
            ? WolverineContinue.NoProblems
            : new ProblemDetails { Detail = refusal, Status = 400 };
    }

    // The SpotBooked is appended to the boundary, and tagged where Marten builds it: the class by its [DcbTag]
    // member, the member by the typed tag rule. No WithTag here. A DcbConcurrencyException on the save is a 409
    [WolverinePost("/api/bookings")]
    [EmptyResponse]
    public static SpotBooked Post(BookSpot command, [DcbModel] BookingDecision decision)
        => new(decision.Class!, command.MemberId);
}

#endregion
