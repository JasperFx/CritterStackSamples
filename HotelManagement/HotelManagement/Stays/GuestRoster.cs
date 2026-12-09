using JasperFx;

namespace HotelManagement.Stays;

/// <summary>One checked-in booking: who is staying, and whether they are at the hotel right now.</summary>
public class GuestRoster
{
    [Identity] public Guid BookingId { get; set; }
    public string Email { get; set; } = "";
    public string GuestName { get; set; } = "";
    public int RoomNumber { get; set; }
    public DateTimeOffset CheckedInAt { get; set; }
    public DateTimeOffset CheckOutBy { get; set; }
    public bool IsPresent { get; set; }

    public void Apply(CheckedIn e)
    {
        // TODO: fold CheckedIn into the view
    }

    public void Apply(GuestLeftHotel e)
    {
        // TODO: fold GuestLeftHotel into the view
    }

    public void Apply(GuestArrivedAtHotel e)
    {
        // TODO: fold GuestArrivedAtHotel into the view
    }

    public void Apply(CheckedOut e)
    {
        // TODO: fold CheckedOut into the view
    }
}
