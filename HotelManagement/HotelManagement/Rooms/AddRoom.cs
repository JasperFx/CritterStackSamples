namespace HotelManagement.Rooms;

/// <summary>The Manager adds a room to the hotel's inventory.</summary>
public record AddRoom(int RoomNumber, int Floor, string RoomType, int Capacity, decimal NightlyRate);

/// <summary>A room was added. Its number is its identity. Tagged with the room.</summary>
public record RoomAdded(int RoomNumber, int Floor, string RoomType, int Capacity, decimal NightlyRate);

/// <summary>The state Add Room decides on, folded from its consistency boundary.</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class AddRoomDecision
{
    // TODO: fold the boundary's events
    public void Evolve(JasperFx.Events.IEvent e)
    {
    }
}
