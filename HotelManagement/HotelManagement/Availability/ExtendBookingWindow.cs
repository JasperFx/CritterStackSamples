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
}
