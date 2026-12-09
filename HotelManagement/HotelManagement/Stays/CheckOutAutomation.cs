namespace HotelManagement.Stays;

/// <summary>The Check-out Automation looks at one Guest Roster row.</summary>
public record ReviewGuestRosterRow(Guid BookingId);

/// <summary>Check out a guest who has left after their stay ended.</summary>
public record CheckOutDepartedGuest(Guid BookingId, string Email);

/// <summary>The state Check Out Departed Guest decides on, folded from its consistency boundary.</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class DepartedGuestDecision
{
    // TODO: fold the boundary's events
    public void Evolve(JasperFx.Events.IEvent e)
    {
    }
}
