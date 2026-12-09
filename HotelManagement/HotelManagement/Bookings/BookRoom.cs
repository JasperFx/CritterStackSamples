namespace HotelManagement.Bookings;

/// <summary>A guest books a room for the half-open stay [CheckIn, CheckOut).</summary>
public record BookRoom(string Email, int RoomNumber, DateOnly CheckIn, DateOnly CheckOut, string CardToken);

/// <summary>
/// A room was booked, and 75% of the stay's cost is held on the card. Book Room assigns BookingId and BookedAt.
/// Tagged with the booking and the room.
/// </summary>
public record RoomBooked(
    Guid BookingId,
    int RoomNumber,
    string Email,
    DateOnly CheckIn,
    DateOnly CheckOut,
    string CardToken,
    decimal NightlyRate,
    decimal TotalCost,
    decimal HoldAmount,
    string AuthorizationId,
    DateTimeOffset BookedAt);

/// <summary>The state Book Room decides on, folded from its consistency boundary.</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class BookingDecision
{
    // TODO: fold the boundary's events
    public void Evolve(JasperFx.Events.IEvent e)
    {
    }
}
