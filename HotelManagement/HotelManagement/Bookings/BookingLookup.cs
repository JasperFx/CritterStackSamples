using JasperFx;

namespace HotelManagement.Bookings;

/// <summary>Which room a booking is for, so the Check-in Screen can fill it in.</summary>
public class BookingLookup
{
    [Identity] public Guid BookingId { get; set; }
    public int RoomNumber { get; set; }

    public void Apply(RoomBooked e)
    {
        // TODO: fold RoomBooked into the view
    }
}
