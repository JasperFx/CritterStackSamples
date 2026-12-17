namespace HotelManagement.Rooms;

// One row per room, keyed by its number
public class RoomInventory
{
    public RoomNumber Id { get; set; }
    public int Floor { get; set; }
    public string RoomType { get; set; } = "";
    public int Capacity { get; set; }
    public decimal NightlyRate { get; set; }
}
