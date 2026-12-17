using JasperFx.Events.Aggregation;

namespace HotelManagement.Stays;

[BoundaryAggregate]
public partial class CheckOutDepartedGuestDecision
{
    public Dictionary<Guid, Stay> Stays { get; } = new();
    public bool AtTheHotel { get; private set; }

    public void Apply(CheckedIn e)
    {
        Stays[e.BookingId.Value] = new Stay(e.RoomNumber, e.CheckOut);
        AtTheHotel = true;
    }

    public void Apply(CheckedOut e)
    {
        if (Stays.TryGetValue(e.BookingId.Value, out var stay)) stay.CheckedOut = true;
    }

    public void Apply(GuestLeftHotel _) => AtTheHotel = false;
    public void Apply(GuestArrivedAtHotel _) => AtTheHotel = true;

    public Stay? StayOf(BookingId bookingId) => Stays.GetValueOrDefault(bookingId.Value);

    public class Stay(RoomNumber roomNumber, DateOnly checkOut)
    {
        public RoomNumber RoomNumber { get; } = roomNumber;
        public DateOnly CheckOut { get; } = checkOut;
        public bool CheckedOut { get; set; }
    }
}
