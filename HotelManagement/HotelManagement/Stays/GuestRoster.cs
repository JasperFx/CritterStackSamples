namespace HotelManagement.Stays;

// One row per checked-in booking
public class GuestRoster
{
    public Guid Id { get; set; }
    public GuestEmail Email { get; set; }
    public string GuestName { get; set; } = "";
    public RoomNumber RoomNumber { get; set; }
    public DateTimeOffset CheckedInAt { get; set; }
    public DateTimeOffset CheckOutBy { get; set; }
    public bool IsPresent { get; set; }
}
