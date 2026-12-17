
namespace HotelManagement.Rooms;

// One cleaning job per booking: Scheduled, Needs cleaning, Clean
public class CleaningSchedule
{
    public Guid Id { get; set; }
    public RoomNumber RoomNumber { get; set; }
    public DateOnly GuestCheckOut { get; set; }
    public string CleaningStatus { get; set; } = "";
}
