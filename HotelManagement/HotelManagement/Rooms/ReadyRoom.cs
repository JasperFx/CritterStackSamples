namespace HotelManagement.Rooms;

/// <summary>A Manager marks a room clean from the Maintenance UI.</summary>
public record ReadyRoom(int RoomNumber, string CleanedBy);

/// <summary>A room was cleaned after a checkout. Tagged with the room.</summary>
public record RoomReadied(int RoomNumber, string CleanedBy, DateTimeOffset ReadiedAt);

/// <summary>The state Ready Room decides on, folded from its consistency boundary.</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class ReadyRoomDecision
{
    // TODO: fold the boundary's events
    public void Evolve(JasperFx.Events.IEvent e)
    {
    }
}
