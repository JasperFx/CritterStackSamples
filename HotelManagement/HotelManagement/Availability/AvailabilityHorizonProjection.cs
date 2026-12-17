using HotelManagement.Rooms;
using Marten.Events.Projections;

namespace HotelManagement.Availability;

// One row per room, keyed by its RoomNumber tag: how far its availability has been seeded
public class AvailabilityHorizonProjection : SingleTagProjection<AvailabilityHorizon, RoomNumber>
{
    public AvailabilityHorizon Create(RoomAdded e) => new()
    {
        Id = e.RoomNumber, RoomType = e.RoomType, Capacity = e.Capacity, NightlyRate = e.NightlyRate
    };

    public void Apply(AvailabilityRolled e, AvailabilityHorizon horizon)
    {
        if (horizon.SeededThrough is null || e.ThroughNight > horizon.SeededThrough) horizon.SeededThrough = e.ThroughNight;
    }
}
