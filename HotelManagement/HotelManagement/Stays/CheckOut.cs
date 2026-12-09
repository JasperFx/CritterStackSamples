namespace HotelManagement.Stays;

/// <summary>A guest checks out on the Check-out Screen.</summary>
public record CheckOut(Guid BookingId, string Email);

/// <summary>
/// A booking was checked out, by the guest or by the Check-out Automation. Carries the booking's CheckOut date so an
/// early checkout gives back the nights left. Tagged with the booking, the room and the guest's email.
/// </summary>
public record CheckedOut(Guid BookingId, int RoomNumber, string Email, DateOnly CheckOut, DateTimeOffset CheckedOutAt);

/// <summary>The state Check Out decides on, folded from its consistency boundary.</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class CheckOutDecision
{
    // TODO: fold the boundary's events
    public void Evolve(JasperFx.Events.IEvent e)
    {
    }
}
