
namespace HotelManagement.Availability;

// One row per room: how far its availability has been seeded
public class AvailabilityHorizon
{
    public RoomNumber Id { get; set; }
    public string RoomType { get; set; } = "";
    public int Capacity { get; set; }
    public decimal NightlyRate { get; set; }
    public DateOnly? SeededThrough { get; set; }
}
