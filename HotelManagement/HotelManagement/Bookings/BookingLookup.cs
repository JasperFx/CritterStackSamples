namespace HotelManagement.Bookings;

// Which room a booking is for
public class BookingLookup
{
    public Guid Id { get; set; }
    public RoomNumber RoomNumber { get; set; }
}
