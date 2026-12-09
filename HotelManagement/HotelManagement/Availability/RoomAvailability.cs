using HotelManagement.Bookings;
using HotelManagement.Stays;

namespace HotelManagement.Availability;

/// <summary>One room on one night: the read model's key is (RoomNumber, Night), which no event carries.</summary>
public class RoomAvailability
{
    public string Id { get; set; } = "";
    public int RoomNumber { get; set; }
    public DateOnly Night { get; set; }
    public string RoomType { get; set; } = "";
    public int Capacity { get; set; }
    public decimal NightlyRate { get; set; }
    public bool IsAvailable { get; set; }

    public static string IdFor(int roomNumber, DateOnly night) => $"{roomNumber}:{night:yyyy-MM-dd}";

    public void Apply(AvailabilityRolled e)
    {
        // TODO: fold AvailabilityRolled into the view
    }

    public void Apply(RoomBooked e)
    {
        // TODO: fold RoomBooked into the view
    }

    public void Apply(CheckedOut e)
    {
        // TODO: fold CheckedOut into the view
    }
}
