using JasperFx;

namespace HotelManagement.Rooms;

/// <summary>One room in the hotel's inventory, as Room Added recorded it.</summary>
public class RoomInventory
{
    [Identity] public int RoomNumber { get; set; }
    public int Floor { get; set; }
    public string RoomType { get; set; } = "";
    public int Capacity { get; set; }
    public decimal NightlyRate { get; set; }

    public void Apply(RoomAdded e)
    {
        // TODO: fold RoomAdded into the view
    }
}
