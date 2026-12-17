using JasperFx.Events.Aggregation;

namespace HotelManagement.Rooms;

// At most one room per room number
[BoundaryAggregate]
public partial class AddRoomDecision
{
    public bool Added { get; private set; }

    public void Apply(RoomAdded _) => Added = true;
}
