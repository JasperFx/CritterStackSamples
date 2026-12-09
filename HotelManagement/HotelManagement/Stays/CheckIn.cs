namespace HotelManagement.Stays;

/// <summary>A guest checks in with their booking id and the email they booked with.</summary>
public record CheckIn(Guid BookingId, string Email, int RoomNumber);

/// <summary>A guest checked in. Tagged with the booking and the guest's email.</summary>
public record CheckedIn(Guid BookingId, string Email, string GuestName, int RoomNumber, DateOnly CheckOut, DateTimeOffset CheckedInAt);

/// <summary>The state Check-in decides on, folded from its consistency boundary.</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class CheckInDecision
{
    // TODO: fold the boundary's events
    public void Evolve(JasperFx.Events.IEvent e)
    {
    }
}
