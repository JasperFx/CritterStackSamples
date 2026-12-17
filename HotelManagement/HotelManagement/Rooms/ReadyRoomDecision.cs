using HotelManagement.Stays;
using JasperFx.Events.Aggregation;

namespace HotelManagement.Rooms;

[BoundaryAggregate]
public partial class ReadyRoomDecision
{
    public bool Added { get; private set; }
    public bool NeedsCleaning { get; private set; }

    public void Apply(RoomAdded _) => Added = true;
    public void Apply(CheckedOut _) => NeedsCleaning = true;
    public void Apply(RoomReadied _) => NeedsCleaning = false;
}
