using HotelManagement.Rooms;
using JasperFx.Events.Aggregation;

namespace HotelManagement.Availability;

[BoundaryAggregate]
public partial class RollAvailabilityDecision
{
    public bool Added { get; private set; }
    public DateOnly? SeededThrough { get; private set; }

    public void Apply(RoomAdded _) => Added = true;

    public void Apply(AvailabilityRolled e)
    {
        if (SeededThrough is null || e.ThroughNight > SeededThrough) SeededThrough = e.ThroughNight;
    }
}
