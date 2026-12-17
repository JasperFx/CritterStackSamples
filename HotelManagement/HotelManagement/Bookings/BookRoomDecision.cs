using HotelManagement.Guests;
using HotelManagement.Rooms;
using HotelManagement.Stays;
using JasperFx.Events.Aggregation;

namespace HotelManagement.Bookings;

// The room's history and the guest's registration, folded together
[BoundaryAggregate]
public partial class BookRoomDecision
{
    public bool RoomExists { get; private set; }
    public decimal NightlyRate { get; private set; }
    public bool GuestRegistered { get; private set; }

    // The room's bookings not yet checked out: [CheckIn, CheckOut), the checkout day free for the next guest
    public Dictionary<Guid, NightRangeOfBooking> Bookings { get; } = new();

    public void Apply(RoomAdded e)
    {
        RoomExists = true;
        NightlyRate = e.NightlyRate;
    }

    public void Apply(RoomBooked e) => Bookings[e.BookingId.Value] = new NightRangeOfBooking(e.CheckIn, e.CheckOut);

    // A booking that has been checked out no longer blocks its room
    public void Apply(CheckedOut e) => Bookings.Remove(e.BookingId.Value);

    public void Apply(Registered _) => GuestRegistered = true;

    public bool Overlaps(DateOnly checkIn, DateOnly checkOut)
        => Bookings.Values.Any(x => x.CheckIn < checkOut && checkIn < x.CheckOut);

    public decimal CostOf(DateOnly checkIn, DateOnly checkOut) => NightlyRate * (checkOut.DayNumber - checkIn.DayNumber);

    // 75% of the stay's cost, rounded to the cent
    // TODO: assumed midpoint rounding away from zero (Howard's examples don't hit a midpoint); confirm
    public decimal HoldFor(DateOnly checkIn, DateOnly checkOut)
        => Math.Round(CostOf(checkIn, checkOut) * 0.75m, 2, MidpointRounding.AwayFromZero);
}

public record NightRangeOfBooking(DateOnly CheckIn, DateOnly CheckOut);
