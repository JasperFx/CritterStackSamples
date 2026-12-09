using JasperFx;
using HotelManagement.Rooms;

namespace HotelManagement.Availability;

/// <summary>How far one room's availability has been seeded. Null until its first roll.</summary>
public class AvailabilityHorizon
{
    [Identity] public int RoomNumber { get; set; }
    public string RoomType { get; set; } = "";
    public int Capacity { get; set; }
    public decimal NightlyRate { get; set; }
    public DateOnly? SeededThrough { get; set; }

    public void Apply(RoomAdded e)
    {
        // TODO: fold RoomAdded into the view
    }

    public void Apply(AvailabilityRolled e)
    {
        // TODO: fold AvailabilityRolled into the view
    }
}
