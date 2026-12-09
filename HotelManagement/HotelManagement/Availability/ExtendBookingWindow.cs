using JasperFx.Events.Tags;
using System;
using Wolverine;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Availability;

/// <summary>A clock outside the domain says a week has gone by.</summary>
public record WeekElapsed(DateOnly OccurredAt);

/// <summary>Extend the rolling booking window for the week of <see cref="WeekOf"/>.</summary>
public record ExtendBookingWindow(DateOnly WeekOf);

/// <summary>The booking window now runs from <see cref="WeekOf"/> through <see cref="RequiredThrough"/>. Tagged with the week.</summary>
public record BookingWindowExtended(DateOnly WeekOf, DateOnly RequiredThrough);

/// <summary>The state Extend Booking Window decides on, folded from its consistency boundary.</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class BookingWindowDecision
{
    // TODO: fold the boundary's events
    public void Evolve(JasperFx.Events.IEvent e)
    {
    }

    public void Apply(BookingWindowExtended e)
    {
        // TODO: fold BookingWindowExtended into the aggregate
    }
}

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'ExtendBookingWindow'.
// It is yours now: the scaffold never writes to this class again.
public static class ExtendBookingWindowHandler
{
    public static EventTagQuery Load(ExtendBookingWindow command)
    {
        // The tags this decision reads -- a DCB tag is a strong-typed identifier:
        //     return EventTagQuery.For(command.SomeId).Or(command.OtherId);
        throw new NotImplementedException("TODO: the tags ExtendBookingWindow reads");
    }

    public static BookingWindowExtended Handle(
        ExtendBookingWindow command,
        [DcbModel] BookingWindowDecision bookingWindowDecision)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new BookingWindowExtended(...);   // appended through the BookingWindowDecision boundary
        throw new NotImplementedException("TODO: ExtendBookingWindow");
    }
}
